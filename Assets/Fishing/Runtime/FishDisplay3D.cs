using UnityEngine;

namespace VanCan
{
    internal sealed class FishDisplay3D
    {
        internal readonly Transform Root;
        private readonly Material body;
        private readonly Material fins;
        private readonly Material eye;
        private readonly Material pupil;
        private readonly Mesh bodyMesh;
        private readonly Mesh finMesh;

        private static readonly int[] Scales =
        {
            0xDDAB55, 0x77A89A, 0x69A8C8, 0xAB7972, 0xD97E4B, 0x9B84BB
        };

        internal FishDisplay3D(Transform parent)
        {
            Root = new GameObject("Catch display").transform;
            Root.SetParent(parent, false);
            body = CreateMaterial(0xDDAB55, .64f);
            fins = CreateMaterial(0x99582F, .47f);
            eye = CreateMaterial(0xFCE5AC, .55f);
            pupil = CreateMaterial(0x13202A, .48f);

            bodyMesh = CreateBody();
            AddMesh("Scales", bodyMesh, body);
            finMesh = CreateFins();
            AddMesh("Fins and tail", finMesh, fins);
            for (int sign = -1; sign <= 1; sign += 2)
            {
                Sphere("Eye", new Vector3(-.51f, .10f, .246f * sign), new Vector3(.15f, .145f, .067f), eye);
                Sphere("Eye pupil", new Vector3(-.533f, .103f, .276f * sign), new Vector3(.077f, .086f, .042f), pupil);
            }
        }

        internal void Show(Camera camera, int fishIndex, float time)
        {
            Root.gameObject.SetActive(fishIndex >= 0);
            if (fishIndex < 0) return;

            Paint(fishIndex);
            Root.localScale = Vector3.one;
            Vector3 position = camera.ViewportToWorldPoint(new Vector3(.775f, .59f, 4.5f));
            Root.SetPositionAndRotation(position + camera.transform.up * (Mathf.Sin(time * 1.8f) * .065f),
                camera.transform.rotation * Quaternion.Euler(2, Mathf.Sin(time * 1.3f) * 22f, -12));
        }

        internal void ShowStruggling(int fishIndex, Vector3 floatPosition, float time, bool surging)
        {
            Root.gameObject.SetActive(true);
            Paint(fishIndex);
            Root.localScale = Vector3.one * .55f;
            float roll = Mathf.Sin(time * (surging ? 18f : 8f));
            Root.SetPositionAndRotation(
                new Vector3(floatPosition.x + .48f, (surging ? .16f : .025f) + roll * .045f, floatPosition.z),
                Quaternion.Euler(roll * (surging ? 29f : 9f), roll * (surging ? 25f : 12f), roll * 8f));
        }

        private void Paint(int fishIndex)
        {
            Color paint = Hue(Scales[(fishIndex / 4) % Scales.Length]);
            body.color = Color.Lerp(paint, Hue(0xFFD69A), (fishIndex % 4) * .075f);
            fins.color = Color.Lerp(paint, Hue(0x9F3029), .36f);
        }

        internal void Release()
        {
            Object.Destroy(Root.gameObject);
            Object.Destroy(bodyMesh);
            Object.Destroy(finMesh);
            Object.Destroy(body);
            Object.Destroy(fins);
            Object.Destroy(eye);
            Object.Destroy(pupil);
        }

        private static Mesh CreateBody()
        {
            const int sides = 16;
            float[] axis = { -.828f, -.775f, -.69f, -.53f, -.28f, .03f, .32f, .59f, .79f, .88f };
            float[] radii = { .035f, .13f, .245f, .333f, .395f, .353f, .278f, .174f, .103f, .058f };
            var positions = new Vector3[axis.Length * sides];
            var triangles = new int[(axis.Length - 1) * sides * 6];
            int triangle = 0;
            for (int ring = 0; ring < axis.Length; ring++)
            for (int side = 0; side < sides; side++)
            {
                float angle = 2 * Mathf.PI * side / sides;
                int a = ring * sides + side;
                positions[a] = new Vector3(axis[ring], Mathf.Cos(angle) * radii[ring],
                    Mathf.Sin(angle) * radii[ring] * .74f);
                if (ring == axis.Length - 1) continue;
                int b = ring * sides + (side + 1) % sides;
                triangles[triangle++] = a;
                triangles[triangle++] = b;
                triangles[triangle++] = a + sides;
                triangles[triangle++] = b;
                triangles[triangle++] = b + sides;
                triangles[triangle++] = a + sides;
            }
            var mesh = new Mesh { name = "Fish body", vertices = positions, triangles = triangles };
            mesh.RecalculateNormals();
            return mesh;
        }

        private static Mesh CreateFins()
        {
            var points = new[]
            {
                new Vector3(.77f, .04f, 0), new Vector3(1.40f, .47f, .04f),
                new Vector3(1.24f, -.01f, .06f), new Vector3(1.38f, -.40f, .04f),
                new Vector3(-.36f, .30f, 0), new Vector3(.06f, .60f, .04f), new Vector3(.43f, .23f, 0),
                new Vector3(.06f, -.24f, 0), new Vector3(.54f, -.38f, .04f), new Vector3(.53f, -.13f, 0),
                new Vector3(-.27f, -.06f, -.19f), new Vector3(.17f, -.29f, -.42f),
                new Vector3(.24f, -.10f, -.26f), new Vector3(-.27f, -.06f, .19f),
                new Vector3(.17f, -.29f, .42f), new Vector3(.24f, -.10f, .26f)
            };
            int[] front = { 0,1,2, 0,2,3, 4,5,6, 7,8,9, 10,11,12, 13,14,15 };
            var doubleSided = new int[front.Length * 2];
            var vertices = new Vector3[points.Length * 2];
            for (int index = 0; index < points.Length; index++)
            {
                vertices[index] = points[index];
                vertices[index + points.Length] = points[index];
            }
            for (int index = 0; index < front.Length; index++)
            {
                doubleSided[index] = front[index];
                doubleSided[index + front.Length] = front[front.Length - index - 1] + points.Length;
            }
            var mesh = new Mesh { name = "Fish silhouette fins", vertices = vertices, triangles = doubleSided };
            mesh.RecalculateNormals();
            return mesh;
        }

        private void AddMesh(string name, Mesh mesh, Material material)
        {
            var instance = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            instance.transform.SetParent(Root, false);
            instance.GetComponent<MeshFilter>().sharedMesh = mesh;
            instance.GetComponent<MeshRenderer>().sharedMaterial = material;
        }

        private void Sphere(string name, Vector3 position, Vector3 size, Material material)
        {
            GameObject instance = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            instance.name = name;
            instance.transform.SetParent(Root, false);
            instance.transform.localPosition = position;
            instance.transform.localScale = size;
            instance.GetComponent<Renderer>().sharedMaterial = material;
            Object.Destroy(instance.GetComponent<Collider>());
        }

        private static Material CreateMaterial(int hex, float gloss)
        {
            var material = new Material(WorldArt3D.LitShader) { color = Hue(hex) };
            material.SetFloat("_Glossiness", gloss);
            material.SetFloat("_Metallic", .10f);
            return material;
        }

        private static Color Hue(int h) => new Color32((byte)(h >> 16), (byte)(h >> 8), (byte)h, 255);
    }
}
