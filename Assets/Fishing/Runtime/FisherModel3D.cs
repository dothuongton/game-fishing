using System;
using System.Collections.Generic;
using UnityEngine;

namespace VanCan
{
    internal sealed class FisherModel3D
    {
        private const int RodRings = 12;
        private const int RodSides = 6;
        private static readonly Dictionary<string, PartMesh> MeshCache = new Dictionary<string, PartMesh>();
        private static Palette paint;
        // Relative to the motorbike rider anchor when the model faces +X.
        private static readonly Vector3 SeatOffset = new Vector3(0, 0.65f, 0);
        private static readonly Vector3 HandlebarGrip = new Vector3(0.265f, 0.26f, 0.59f);

        private readonly Transform torso;
        private readonly Transform head;
        private readonly Limb rightArm;
        private readonly Limb leftArm;
        private readonly Limb rightLeg;
        private readonly Limb leftLeg;
        private readonly Transform rod;
        private readonly Mesh blank;
        private readonly List<OutfitPart> outfit = new List<OutfitPart>();
        private Transform fishingHat;
        private Transform ridingKit;
        private Transform ridingHelmet;
        private RiderScarf scarf;
        private readonly Vector3[] rodVertices = new Vector3[RodRings * RodSides];
        private readonly Vector3[] rodNormals = new Vector3[RodRings * RodSides];

        private Vector3 rightElbow;
        private Vector3 leftElbow;
        private Vector3 rightWrist;
        private Vector3 leftWrist;
        private Vector3 rodAim;
        private float bend = -1;
        private float previousTime;
        private float castStarted = float.NegativeInfinity;
        private bool wasCasting;
        private bool initialized;
        private bool driving;
        private Vector3 standingRootPosition;

        public Transform Root { get; }
        public Transform RodTip { get; }

        public static FisherModel3D Create(Transform parent)
        {
            if (paint == null || paint.Jacket == null)
                paint = new Palette();

            return new FisherModel3D(parent);
        }

        private FisherModel3D(Transform parent)
        {
            Root = Joint(parent, "Fisher · Minh", Vector3.zero);
            torso = Joint(Root, "Torso rig", new Vector3(0, 0.79f, 0));
            head = Joint(torso, "Head rig", new Vector3(0, 0.43f, 0.018f));
            BuildTorso();
            BuildHead();

            rightArm = BuildArm("Right", 1);
            leftArm = BuildArm("Left", -1);
            rightLeg = BuildLeg("Right", 1);
            leftLeg = BuildLeg("Left", -1);

            rod = Joint(rightArm.End, "Cork-grip rod", Vector3.zero);
            AddPart(rod, "Rod grip and reel", BuildReel);
            blank = BuildBlank();
            var blankObject = Joint(rod, "Flexible graphite blank", Vector3.zero);
            blankObject.gameObject.AddComponent<MeshFilter>().sharedMesh = blank;
            blankObject.gameObject.AddComponent<MeshRenderer>().sharedMaterials = new[] { paint.Graphite, paint.HatBand };
            RodTip = Joint(rod, "Line attachment", Vector3.zero);
            UpdateBlank(0.045f);
            Pose(0, false, false, false);
        }

        public void Release()
        {
            UnityEngine.Object.Destroy(blank);
            scarf?.Release();
        }

        public void Pose(float time, bool fishing, bool cast, bool pull, bool walking = false)
        {
            if (driving)
            {
                Root.localPosition = standingRootPosition;
                rightLeg.Upper.localPosition = StandingHip(1);
                leftLeg.Upper.localPosition = StandingHip(-1);
                DressForRide(false);
                initialized = false;
                driving = false;
            }

            float elapsed = initialized ? Mathf.Clamp(time - previousTime, 0, 0.1f) : 1;
            previousTime = time;
            float mix = initialized ? 1 - Mathf.Exp(-13 * elapsed) : 1;
            initialized = true;
            if (fishing && cast && !wasCasting)
                castStarted = time;
            else if (!fishing)
                castStarted = float.NegativeInfinity;
            wasCasting = fishing && cast;

            float breath = Mathf.Sin(time * 2.45f);
            float shift = Mathf.Sin(time * 1.24f);
            float castTime = time - castStarted;
            bool casting = fishing && castTime >= 0 && castTime < 0.66f;
            float swing = casting ? Mathf.Sin(Mathf.Clamp01(castTime / 0.66f) * Mathf.PI) : 0;
            float recoil = casting ? Mathf.Sin(Mathf.Clamp01(castTime / 0.23f) * Mathf.PI) : 0;
            float tug = pull ? 1 : 0;

            torso.localPosition = new Vector3(shift * 0.009f, 0.79f + breath * 0.008f - tug * 0.018f, tug * -0.015f);
            torso.localRotation = Quaternion.Euler(-2.5f + 5 * tug - 6 * swing, 4 * shift - 8 * recoil, shift * 2 - 3 * tug);
            head.localRotation = Quaternion.Euler(fishing ? 3 + 2 * breath - 5 * tug : 2 * breath, fishing ? -3 + 2 * shift : 10 * shift, 2 * breath);

            Vector3 rightTarget = fishing
                ? new Vector3(0.205f + 0.055f * recoil, 0.20f + 0.112f * tug + 0.15f * swing, 0.34f - 0.135f * tug - 0.24f * recoil + 0.11f * swing)
                : new Vector3(0.29f, -0.095f + breath * 0.009f, 0.035f + 0.036f * shift);
            Vector3 leftTarget = fishing
                ? new Vector3(0.072f + 0.09f * tug, 0.16f + 0.085f * tug + 0.08f * swing, 0.27f - 0.115f * tug + 0.05f * swing)
                : new Vector3(-0.27f, -0.073f - breath * 0.01f, 0.072f - 0.036f * shift);
            Vector3 rightHint = fishing ? new Vector3(0.65f, 0.04f, 0.04f) : new Vector3(0.5f, 0.1f, -0.02f);
            Vector3 leftHint = fishing ? new Vector3(-0.45f, 0.045f, 0.055f) : new Vector3(-0.5f, 0.1f, -0.02f);
            rightWrist = Vector3.Lerp(rightWrist, rightTarget, mix);
            leftWrist = Vector3.Lerp(leftWrist, leftTarget, mix);
            rightElbow = Vector3.Lerp(rightElbow, Elbow(rightArm.Upper.localPosition, rightWrist, rightHint), mix);
            leftElbow = Vector3.Lerp(leftElbow, Elbow(leftArm.Upper.localPosition, leftWrist, leftHint), mix);
            SetLimb(rightArm, rightElbow, rightWrist, 0.219f, 0.219f);
            SetLimb(leftArm, leftElbow, leftWrist, 0.219f, 0.219f);

            float stance = fishing ? 1 : 0;
            float gait = walking ? Mathf.Sin(time * 11f) : shift;
            SetLeg(rightLeg, 1, gait, stance, walking);
            SetLeg(leftLeg, -1, gait, stance, walking);

            if (rod.gameObject.activeSelf != fishing)
                rod.gameObject.SetActive(fishing);

            if (fishing)
            {
                Vector3 aim = new Vector3(0.085f - 0.18f * recoil, 0.61f + 0.32f * tug - 0.4f * swing + 0.62f * recoil, 0.79f - 0.27f * tug + 0.25f * swing - 1.36f * recoil);
                rodAim = Vector3.Lerp(rodAim, aim, mix);
                rightArm.End.localRotation = Quaternion.LookRotation(rodAim.normalized, Vector3.up) * Quaternion.Euler(90, 0, 0);
                leftArm.End.localRotation = Quaternion.Euler(-23 - 9 * tug, 10, 25);
                float desiredBend = 0.071f + 0.235f * tug + 0.095f * swing + breath * (pull ? 0.013f : 0.006f);
                UpdateBlank(Mathf.Lerp(bend, desiredBend, mix));
            }
            else
            {
                rodAim = new Vector3(0.08f, 0.61f, 0.79f);
                rightArm.End.localRotation = Quaternion.Euler(8, -10, -12);
                leftArm.End.localRotation = Quaternion.Euler(12, 12, 20);
            }
        }

        public void PoseDriving(float time)
        {
            if (!driving)
            {
                standingRootPosition = Root.localPosition;
                Root.localPosition += SeatOffset;
                DressForRide(true);
                driving = true;
            }

            if (rod.gameObject.activeSelf)
                rod.gameObject.SetActive(false);

            float breath = Mathf.Sin(time * 2.4f);
            float steering = Mathf.Sin(time * 1.35f);
            torso.localPosition = new Vector3(steering * 0.007f, 0.105f + breath * 0.005f, 0.116f);
            torso.localRotation = Quaternion.Euler(19 + breath * 0.8f, steering * 2.2f, steering * -1.5f);
            head.localRotation = Quaternion.Euler(-15 + breath * 1.8f, 24 + 5 * Mathf.Sin(time * 0.85f), steering * 1.5f);

            GripHandlebar(rightArm, 1, steering);
            GripHandlebar(leftArm, -1, steering);
            SetDrivingLeg(rightLeg, 1);
            SetDrivingLeg(leftLeg, -1);
            scarf.Pose(time);
        }

        private void GripHandlebar(Limb arm, int side, float steering)
        {
            var grip = new Vector3(side * HandlebarGrip.x, HandlebarGrip.y, HandlebarGrip.z);
            Quaternion toChest = Quaternion.Inverse(torso.localRotation);
            Vector3 wrist = toChest * (grip - torso.localPosition);
            Vector3 hint = new Vector3(side * 0.52f, 0.11f, 0.065f);
            Vector3 elbow = Elbow(arm.Upper.localPosition, wrist, hint);
            SetLimb(arm, elbow, wrist, 0.219f, 0.219f);
            arm.End.localRotation = toChest * Quaternion.Euler(8 + steering * 4, 12 * side, -73 * side);
        }

        private static void SetDrivingLeg(Limb leg, int side)
        {
            leg.Upper.localPosition = new Vector3(side * 0.104f, 0.065f, 0.044f);
            Vector3 knee = new Vector3(side * 0.243f, -0.113f, 0.262f);
            Vector3 ankle = new Vector3(side * 0.313f, -0.323f, 0.065f);
            SetLimb(leg, knee, ankle, 0.319f, 0.297f);
            leg.End.localRotation = Quaternion.Euler(3, side * 9, 0);
        }

        private static Vector3 StandingHip(int side) => new Vector3(side * 0.103f, 0.73f, 0);

        private void DressForRide(bool ride)
        {
            if (ridingKit == null)
                BuildRidingKit();

            fishingHat.gameObject.SetActive(!ride);
            ridingKit.gameObject.SetActive(ride);
            ridingHelmet.gameObject.SetActive(ride);
            foreach (OutfitPart part in outfit)
                part.Renderer.sharedMaterials = ride ? part.Riding : part.Fishing;
        }

        private void BuildRidingKit()
        {
            paint.PrepareRiding();
            ridingHelmet = AddPart(head, "Cream enamel half helmet", model =>
            {
                model.Profile(paint.HelmetLining, 32,
                    new Ring(0.208f, 0.129f, 0.116f, 0, -0.012f),
                    new Ring(0.213f, 0.143f, 0.125f, 0, -0.007f),
                    new Ring(0.223f, 0.148f, 0.128f, 0, -0.005f));
                model.Profile(paint.HelmetShell, 32,
                    new Ring(0.217f, 0.145f, 0.127f, 0, -0.006f),
                    new Ring(0.23f, 0.152f, 0.132f, 0, -0.008f),
                    new Ring(0.247f, 0.153f, 0.132f, 0, -0.011f),
                    new Ring(0.267f, 0.149f, 0.131f, 0, -0.015f),
                    new Ring(0.29f, 0.139f, 0.124f, 0, -0.021f),
                    new Ring(0.314f, 0.124f, 0.113f, 0, -0.025f),
                    new Ring(0.336f, 0.101f, 0.093f, 0, -0.028f),
                    new Ring(0.352f, 0.074f, 0.071f, 0, -0.029f),
                    new Ring(0.362f, 0.043f, 0.04f, 0, -0.029f),
                    new Ring(0.367f, 0.012f, 0.012f, 0, -0.029f));
                model.Profile(paint.HelmetTrim, 32,
                    new Ring(0.218f, 0.147f, 0.128f, 0, -0.005f),
                    new Ring(0.223f, 0.149f, 0.13f, 0, -0.007f));
                model.Blob(paint.HelmetLining, new Vector3(0, 0.223f, 0.104f),
                    new Vector3(0.225f, 0.014f, 0.077f), Quaternion.Euler(7, 0, 0));
                model.Blob(paint.HelmetShell, new Vector3(0, 0.231f, 0.104f),
                    new Vector3(0.226f, 0.019f, 0.079f), Quaternion.Euler(7, 0, 0));
                model.Blob(paint.Hair, new Vector3(-0.035f, 0.213f, 0.104f),
                    new Vector3(0.076f, 0.021f, 0.024f), Quaternion.Euler(0, -9, 13));
                model.Blob(paint.Hair, new Vector3(0.04f, 0.209f, 0.102f),
                    new Vector3(0.057f, 0.023f, 0.026f), Quaternion.Euler(0, 12, -19));
                for (int side = -1; side <= 1; side += 2)
                {
                    Quaternion plate = Quaternion.Euler(8, 72 * side, -7 * side);
                    model.Box(paint.HelmetTrim, new Vector3(side * 0.147f, 0.252f, 0.018f),
                        new Vector3(0.046f, 0.013f, 0.008f), plate);
                    model.Blob(paint.Hair, new Vector3(side * 0.113f, 0.185f, 0.063f),
                        new Vector3(0.035f, 0.079f, 0.035f), Quaternion.Euler(-7, side * 10, side * 16));
                    model.Blob(paint.Brass, new Vector3(side * 0.152f, 0.223f, 0.02f),
                        new Vector3(0.015f, 0.021f, 0.021f));
                    model.Seam(paint.HelmetLining, new Vector3(side * 0.139f, 0.213f, 0.017f),
                        new Vector3(side * 0.111f, 0.081f, 0.067f), 0.008f);
                    model.Seam(paint.HelmetLining, new Vector3(side * 0.111f, 0.081f, 0.067f),
                        new Vector3(side * 0.051f, 0.041f, 0.079f), 0.008f);
                }
                model.Seam(paint.HelmetLining, new Vector3(-0.052f, 0.041f, 0.079f),
                    new Vector3(0.05f, 0.041f, 0.079f), 0.008f);
                model.Box(paint.Brass, new Vector3(0.095f, 0.064f, 0.081f),
                    new Vector3(0.022f, 0.019f, 0.007f), Quaternion.Euler(0, 24, 26));
            });

            ridingKit = Joint(torso, "Riding garment details", Vector3.zero);
            AddPart(ridingKit, "Vest shoulder tabs and metal zipper", model =>
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    Quaternion tilt = Quaternion.Euler(-7, side * 18, side * -7);
                    model.Box(paint.RidingPocket, new Vector3(side * 0.1f, 0.285f, 0.102f),
                        new Vector3(0.092f, 0.063f, 0.037f), tilt);
                    model.Box(paint.RidingPiping, new Vector3(side * 0.098f, 0.309f, 0.122f),
                        new Vector3(0.088f, 0.023f, 0.017f), tilt);
                    model.Blob(paint.Brass, new Vector3(side * 0.097f, 0.303f, 0.133f),
                        new Vector3(0.012f, 0.012f, 0.012f));
                    model.Box(paint.RidingPiping, new Vector3(side * 0.121f, 0.355f, 0.055f),
                        new Vector3(0.042f, 0.019f, 0.107f), tilt);
                    for (int stitch = 0; stitch < 4; stitch++)
                    {
                        float x = side * (0.063f + stitch * 0.019f);
                        model.Box(paint.RidingThread, new Vector3(x, 0.127f, 0.138f - stitch * 0.004f),
                            new Vector3(0.009f, 0.0035f, 0.006f), tilt);
                    }
                }

                for (int tooth = 0; tooth < 8; tooth++)
                {
                    model.Box(paint.Brass, new Vector3(0, 0.111f + 0.024f * tooth, 0.122f),
                        new Vector3(0.014f, 0.0045f, 0.008f), Quaternion.identity);
                }
                model.Box(paint.Brass, new Vector3(0, 0.288f, 0.13f), new Vector3(0.012f, 0.031f, 0.013f),
                    Quaternion.Euler(13, 0, 6));
                model.Profile(paint.ScarfBand, 14, new Ring(0.373f, 0.075f, 0.069f, 0, 0.015f),
                    new Ring(0.389f, 0.082f, 0.073f, 0, 0.014f), new Ring(0.421f, 0.071f, 0.059f, 0, 0.015f));
                model.Blob(paint.ScarfPale, new Vector3(0.015f, 0.391f, -0.052f), new Vector3(0.086f, 0.055f, 0.078f),
                    Quaternion.Euler(0, 8, 19));
                model.Blob(paint.ScarfBand, new Vector3(-0.006f, 0.392f, -0.065f), new Vector3(0.065f, 0.047f, 0.059f),
                    Quaternion.Euler(20, -11, -23));
            });
            scarf = new RiderScarf(ridingKit, paint.ScarfCloth);
        }

        private void AddOutfitPart(Transform parent, string name, Action<Geometry> author)
        {
            Transform visual = AddPart(parent, name, author);
            MeshRenderer renderer = visual.GetComponent<MeshRenderer>();
            outfit.Add(new OutfitPart(renderer));
        }

        private void BuildTorso()
        {
            AddOutfitPart(torso, "Canvas vest and corduroy shirt", model =>
            {
                model.Profile(paint.Trousers, 14, new Ring(-0.103f, 0.138f, 0.091f), new Ring(-0.04f, 0.171f, 0.108f),
                    new Ring(0.079f, 0.154f, 0.102f));
                model.Profile(paint.Shirt, 14, new Ring(0.017f, 0.144f, 0.086f), new Ring(0.106f, 0.174f, 0.101f),
                    new Ring(0.254f, 0.193f, 0.11f), new Ring(0.342f, 0.202f, 0.088f),
                    new Ring(0.394f, 0.094f, 0.067f));
                model.Profile(paint.Jacket, 14, new Ring(0.067f, 0.163f, 0.101f), new Ring(0.094f, 0.18f, 0.114f),
                    new Ring(0.241f, 0.191f, 0.115f), new Ring(0.336f, 0.196f, 0.095f),
                    new Ring(0.365f, 0.159f, 0.084f));
                model.Box(paint.Shirt, new Vector3(0, 0.262f, 0.108f), new Vector3(0.034f, 0.204f, 0.021f), Quaternion.identity);
                model.Box(paint.JacketEdge, new Vector3(-0.024f, 0.242f, 0.125f), new Vector3(0.012f, 0.242f, 0.012f), Quaternion.identity);
                model.Box(paint.JacketEdge, new Vector3(0.024f, 0.242f, 0.125f), new Vector3(0.012f, 0.242f, 0.012f), Quaternion.identity);

                for (int side = -1; side <= 1; side += 2)
                {
                    Quaternion turn = Quaternion.Euler(0, side * 14, side * -3);
                    model.Box(paint.JacketEdge, new Vector3(side * 0.091f, 0.145f, 0.108f), new Vector3(0.108f, 0.078f, 0.039f), turn);
                    model.Box(paint.Pocket, new Vector3(side * 0.09f, 0.156f, 0.131f), new Vector3(0.091f, 0.047f, 0.015f), turn);
                    model.Box(paint.Brass, new Vector3(side * 0.092f, 0.154f, 0.141f), new Vector3(0.013f, 0.013f, 0.007f), turn);
                    model.Seam(paint.Pocket, new Vector3(side * 0.143f, 0.2f, 0.076f),
                        new Vector3(side * 0.16f, 0.334f, 0.056f), 0.006f);
                }

                model.Box(paint.Graphite, new Vector3(-0.093f, 0.283f, 0.106f), new Vector3(0.079f, 0.041f, 0.022f), Quaternion.Euler(0, -12, 4));
                model.Box(paint.HatBand, new Vector3(-0.095f, 0.285f, 0.119f), new Vector3(0.054f, 0.022f, 0.007f), Quaternion.Euler(0, -12, 4));
                model.Profile(paint.Graphite, 14, new Ring(0.019f, 0.168f, 0.108f), new Ring(0.071f, 0.173f, 0.108f));
                model.Box(paint.Brass, new Vector3(0, 0.045f, 0.114f), new Vector3(0.052f, 0.044f, 0.024f), Quaternion.identity);
                model.Box(paint.Graphite, new Vector3(0, 0.045f, 0.13f), new Vector3(0.024f, 0.021f, 0.007f), Quaternion.identity);

                model.Box(paint.Trousers, new Vector3(0, 0.213f, -0.118f), new Vector3(0.25f, 0.229f, 0.11f), Quaternion.Euler(-7, 0, 0));
                model.Box(paint.Pocket, new Vector3(0, 0.229f, -0.175f), new Vector3(0.177f, 0.11f, 0.032f), Quaternion.Euler(-7, 0, 0));
                model.Blob(paint.Skin, new Vector3(0, 0.4f, 0.018f), new Vector3(0.107f, 0.118f, 0.107f));
            });
        }

        private void BuildHead()
        {
            AddPart(head, "Fisher face", model =>
            {
                model.Profile(paint.Skin, 22, new Ring(0.019f, 0.049f, 0.046f, 0, 0.019f),
                    new Ring(0.035f, 0.077f, 0.067f, 0, 0.019f),
                    new Ring(0.057f, 0.096f, 0.084f, 0, 0.017f),
                    new Ring(0.095f, 0.112f, 0.097f, 0, 0.013f),
                    new Ring(0.128f, 0.121f, 0.105f, 0, 0.006f),
                    new Ring(0.171f, 0.126f, 0.111f), new Ring(0.22f, 0.123f, 0.105f),
                    new Ring(0.259f, 0.105f, 0.09f), new Ring(0.279f, 0.05f, 0.052f));
                model.Blob(paint.Hair, new Vector3(0, 0.173f, -0.044f), new Vector3(0.248f, 0.197f, 0.161f));
                for (int side = -1; side <= 1; side += 2)
                {
                    model.Blob(paint.Skin, new Vector3(side * 0.129f, 0.133f, 0.007f), new Vector3(0.038f, 0.068f, 0.052f));
                    model.Blob(paint.Blush, new Vector3(side * 0.143f, 0.132f, 0.023f), new Vector3(0.016f, 0.031f, 0.024f));
                    model.Blob(paint.Blush, new Vector3(side * 0.073f, 0.111f, 0.097f), new Vector3(0.055f, 0.028f, 0.022f));
                    model.Blob(paint.Shirt, new Vector3(side * 0.047f, 0.166f, 0.105f), new Vector3(0.047f, 0.026f, 0.018f));
                    model.Blob(paint.Graphite, new Vector3(side * 0.044f + 0.004f, 0.165f, 0.115f), new Vector3(0.018f, 0.023f, 0.009f));
                    model.Blob(paint.Hair, new Vector3(side * 0.05f, 0.195f, 0.106f), new Vector3(0.05f, 0.017f, 0.024f), Quaternion.Euler(0, side * 10, side * -12));
                    model.Blob(paint.Hair, new Vector3(side * 0.11f, 0.153f, 0.032f), new Vector3(0.027f, 0.075f, 0.06f));
                }

                model.Blob(paint.Skin, new Vector3(0, 0.14f, 0.112f), new Vector3(0.04f, 0.058f, 0.05f), Quaternion.Euler(-14, 0, 0));
                model.Blob(paint.Blush, new Vector3(0, 0.12f, 0.126f), new Vector3(0.032f, 0.014f, 0.021f));
                model.Seam(paint.Hair, new Vector3(-0.038f, 0.078f, 0.095f), new Vector3(0.007f, 0.073f, 0.111f), 0.005f);
                model.Seam(paint.Hair, new Vector3(0.007f, 0.073f, 0.111f), new Vector3(0.037f, 0.083f, 0.098f), 0.005f);
                model.Blob(paint.Blush, new Vector3(0.007f, 0.058f, 0.101f), new Vector3(0.042f, 0.019f, 0.021f));

            });

            fishingHat = AddPart(head, "Canvas bucket hat", model =>
            {
                model.Profile(paint.HatEdge, 18, new Ring(0.25f, 0.192f, 0.192f, 0, 0.014f),
                    new Ring(0.265f, 0.206f, 0.199f, 0, 0.015f), new Ring(0.283f, 0.193f, 0.185f, 0, 0.015f));
                model.Profile(paint.Hat, 18, new Ring(0.278f, 0.188f, 0.177f, 0, 0.015f),
                    new Ring(0.295f, 0.155f, 0.146f), new Ring(0.335f, 0.136f, 0.13f),
                    new Ring(0.418f, 0.115f, 0.117f, 0, -0.011f), new Ring(0.431f, 0.087f, 0.09f, 0, -0.014f));
                model.Profile(paint.HatBand, 18, new Ring(0.302f, 0.152f, 0.142f), new Ring(0.327f, 0.141f, 0.135f));
                model.Box(paint.Brass, new Vector3(0.049f, 0.318f, 0.134f), new Vector3(0.04f, 0.028f, 0.009f), Quaternion.Euler(0, 16, -12));
                model.Seam(paint.HatBand, new Vector3(-0.15f, 0.248f, 0.013f), new Vector3(-0.117f, 0.081f, -0.012f), 0.006f);
                model.Seam(paint.HatBand, new Vector3(0.15f, 0.248f, 0.013f), new Vector3(0.117f, 0.081f, -0.012f), 0.006f);
            });
        }

        private Limb BuildArm(string name, int sign)
        {
            var limb = new Limb(torso, name + " arm", new Vector3(0.188f * sign, 0.342f, 0.003f));
            AddOutfitPart(limb.Upper, "Upper sleeve", model =>
            {
                model.Profile(paint.Shirt, 10, new Ring(-0.215f, 0.05f, 0.05f), new Ring(-0.184f, 0.064f, 0.059f),
                    new Ring(-0.088f, 0.073f, 0.071f), new Ring(-0.007f, 0.074f, 0.068f), new Ring(0.036f, 0.05f, 0.045f));
                model.Profile(paint.Jacket, 10, new Ring(-0.064f, 0.073f, 0.072f),
                    new Ring(-0.043f, 0.079f, 0.074f), new Ring(0.01f, 0.073f, 0.067f), new Ring(0.039f, 0.05f, 0.046f));
                model.Seam(paint.Hat, new Vector3(0, -0.177f, 0.061f), new Vector3(0, -0.091f, 0.071f), 0.005f);
            });

            AddOutfitPart(limb.Lower, "Rolled cuff and forearm", model =>
            {
                model.Blob(paint.Skin, new Vector3(0, -0.12f, 0), new Vector3(0.097f, 0.255f, 0.091f));
                model.Profile(paint.Shirt, 10, new Ring(-0.096f, 0.057f, 0.052f),
                    new Ring(-0.059f, 0.066f, 0.061f), new Ring(0.031f, 0.055f, 0.055f));
                model.Profile(paint.Hat, 10, new Ring(-0.094f, 0.058f, 0.054f), new Ring(-0.076f, 0.062f, 0.057f));
            });

            AddPart(limb.End, name + " gripping hand", model =>
            {
                model.Blob(paint.Skin, Vector3.zero, new Vector3(0.087f, 0.092f, 0.071f), Quaternion.Euler(8, 0, -14 * sign));
                model.Blob(paint.Skin, new Vector3(-0.025f * sign, 0.016f, 0.025f), new Vector3(0.038f, 0.052f, 0.041f),
                    Quaternion.Euler(0, -24 * sign, 20 * sign));
                model.Seam(paint.Blush, new Vector3(0.004f * sign, -0.008f, 0.033f),
                    new Vector3(0.031f * sign, -0.008f, 0.023f), 0.004f);
            });
            return limb;
        }

        private Limb BuildLeg(string name, int side)
        {
            var limb = new Limb(Root, name + " leg", StandingHip(side));
            AddOutfitPart(limb.Upper, "Wader upper", model =>
            {
                model.Profile(paint.Trousers, 11, new Ring(-0.319f, 0.072f, 0.064f),
                    new Ring(-0.207f, 0.075f, 0.075f), new Ring(-0.024f, 0.091f, 0.089f),
                    new Ring(0.02f, 0.074f, 0.069f));
                model.Seam(paint.TrouserSeam, new Vector3(0.059f, -0.058f, 0.055f),
                    new Vector3(0.05f, -0.235f, 0.053f), 0.008f);
            });
            AddOutfitPart(limb.Lower, "Wader knee and boot cuff", model =>
            {
                model.Profile(paint.Trousers, 11, new Ring(-0.268f, 0.057f, 0.058f), new Ring(-0.15f, 0.069f, 0.065f),
                    new Ring(-0.035f, 0.075f, 0.07f), new Ring(0.027f, 0.066f, 0.058f));
                model.Blob(paint.TrouserSeam, new Vector3(0, -0.012f, 0.052f), new Vector3(0.112f, 0.112f, 0.049f));
                model.Profile(paint.Boot, 11, new Ring(-0.297f, 0.065f, 0.063f), new Ring(-0.208f, 0.071f, 0.068f),
                    new Ring(-0.177f, 0.067f, 0.065f));
                model.Profile(paint.BootTrim, 11, new Ring(-0.194f, 0.073f, 0.071f), new Ring(-0.174f, 0.071f, 0.068f));
            });
            AddOutfitPart(limb.End, "Reinforced field boot", model =>
            {
                model.Box(paint.Graphite, new Vector3(0, -0.109f, 0.046f), new Vector3(0.141f, 0.039f, 0.234f), Quaternion.identity);
                model.Blob(paint.Boot, new Vector3(0, -0.026f, 0.015f), new Vector3(0.129f, 0.095f, 0.141f));
                model.Blob(paint.Boot, new Vector3(0, -0.065f, 0.039f), new Vector3(0.134f, 0.107f, 0.229f));
                model.Blob(paint.BootTrim, new Vector3(0, -0.067f, 0.109f), new Vector3(0.13f, 0.078f, 0.098f));
                model.Seam(paint.HatBand, new Vector3(-0.034f, -0.029f, 0.063f), new Vector3(0.035f, -0.029f, 0.063f), 0.005f);
                model.Seam(paint.HatBand, new Vector3(-0.033f, -0.038f, 0.085f), new Vector3(0.034f, -0.038f, 0.085f), 0.005f);
            });
            return limb;
        }

        private static void BuildReel(Geometry model)
        {
            model.Profile(paint.Cork, 9, new Ring(-0.16f, 0.024f, 0.024f), new Ring(-0.14f, 0.03f, 0.03f),
                new Ring(-0.055f, 0.027f, 0.027f), new Ring(0.072f, 0.025f, 0.025f), new Ring(0.117f, 0.017f, 0.017f));
            model.Profile(paint.Graphite, 9, new Ring(-0.167f, 0.022f, 0.022f), new Ring(-0.149f, 0.03f, 0.03f));
            model.Profile(paint.Brass, 9, new Ring(0.074f, 0.027f, 0.027f), new Ring(0.091f, 0.026f, 0.026f));
            model.Seam(paint.Graphite, new Vector3(0, 0.106f, 0), new Vector3(0, 0.089f, 0.054f), 0.025f);
            model.Blob(paint.Graphite, new Vector3(0, 0.073f, 0.072f), new Vector3(0.071f, 0.075f, 0.071f));
            model.Seam(paint.Brass, new Vector3(-0.047f, 0.073f, 0.072f), new Vector3(0.047f, 0.073f, 0.072f), 0.032f);
            model.Seam(paint.HatBand, new Vector3(-0.024f, 0.073f, 0.072f), new Vector3(0.023f, 0.073f, 0.072f), 0.034f);
            model.Seam(paint.Graphite, new Vector3(0.043f, 0.073f, 0.072f), new Vector3(0.077f, 0.041f, 0.091f), 0.009f);
            model.Blob(paint.Graphite, new Vector3(0.085f, 0.038f, 0.092f), new Vector3(0.037f, 0.023f, 0.021f));
        }

        private Mesh BuildBlank()
        {
            var mesh = new Mesh { name = "Low-poly deforming rod", subMeshCount = 2 };
            mesh.MarkDynamic();
            mesh.vertices = rodVertices;
            var baseIndices = new List<int>();
            var tipIndices = new List<int>();
            for (int ring = 0; ring < RodRings - 1; ring++)
            {
                List<int> indices = ring >= RodRings - 3 ? tipIndices : baseIndices;
                for (int side = 0; side < RodSides; side++)
                {
                    int index = ring * RodSides + side;
                    int next = ring * RodSides + (side + 1) % RodSides;
                    AddQuad(indices, index, index + RodSides, next + RodSides, next);
                }
            }

            mesh.SetTriangles(baseIndices, 0, false);
            mesh.SetTriangles(tipIndices, 1, false);
            mesh.bounds = new Bounds(new Vector3(0, 0.68f, 0.2f), new Vector3(0.16f, 1.47f, 1.1f));
            return mesh;
        }

        private void UpdateBlank(float amount)
        {
            if (Mathf.Abs(bend - amount) < 0.002f)
                return;

            bend = amount;
            for (int ring = 0; ring < RodRings; ring++)
            {
                float t = ring / (float)(RodRings - 1);
                float radius = Mathf.Lerp(0.017f, 0.0037f, t);
                Vector3 center = new Vector3(-0.011f * t * t, 0.101f + t * (1.22f - 0.21f * bend), bend * t * t);
                Vector3 tangent = new Vector3(-0.022f * t, 1.22f - 0.21f * bend, 2 * bend * t);
                Vector3 cross = Vector3.Cross(Vector3.right, tangent).normalized;
                for (int side = 0; side < RodSides; side++)
                {
                    float angle = side * (2 * Mathf.PI / RodSides);
                    int index = ring * RodSides + side;
                    Vector3 normal = Vector3.right * Mathf.Cos(angle) + cross * Mathf.Sin(angle);
                    rodVertices[index] = center + radius * normal;
                    rodNormals[index] = normal;
                }

                if (ring == RodRings - 1)
                    RodTip.localPosition = center;
            }

            blank.vertices = rodVertices;
            blank.normals = rodNormals;
            blank.bounds = new Bounds(new Vector3(0, 0.68f, 0.2f), new Vector3(0.16f, 1.47f, 1.1f));
        }

        private static Vector3 Elbow(Vector3 shoulder, Vector3 wrist, Vector3 hint)
        {
            const float upperLength = 0.219f;
            Vector3 direction = wrist - shoulder;
            float reach = Mathf.Clamp(direction.magnitude, 0.01f, upperLength * 1.99f);
            Vector3 outward = Vector3.ProjectOnPlane(hint - shoulder, direction).normalized;
            float offset = Mathf.Sqrt(upperLength * upperLength - reach * reach / 4);
            return Vector3.Lerp(shoulder, wrist, 0.5f) + outward * offset;
        }

        private static void SetLeg(Limb leg, int side, float shift, float stance, bool walking)
        {
            Vector3 ankle = new Vector3(side * (0.118f + 0.025f * stance), 0.126f, side * (0.031f + 0.06f * stance));
            Vector3 knee = new Vector3(side * 0.119f, 0.418f - side * shift * 0.011f, 0.026f + stance * 0.044f);
            if (walking)
            {
                float stride = shift * side;
                ankle += new Vector3(0, Mathf.Max(0, stride) * .10f, stride * .17f);
                knee.z += stride * .085f;
            }
            SetLimb(leg, knee, ankle, 0.319f, 0.297f);
            leg.End.localRotation = Quaternion.Euler(0, side * (7 + stance * 9), 0);
        }

        private static void SetLimb(Limb limb, Vector3 middle, Vector3 end, float upperLength, float lowerLength)
        {
            OrientDown(limb.Upper, middle, upperLength);
            limb.Lower.localPosition = middle;
            OrientDown(limb.Lower, end, lowerLength);
            limb.End.localPosition = end;
        }

        private static void OrientDown(Transform joint, Vector3 target, float length)
        {
            Vector3 direction = target - joint.localPosition;
            joint.localRotation = Quaternion.FromToRotation(Vector3.down, direction);
            joint.localScale = new Vector3(1, direction.magnitude / length, 1);
        }

        private static Transform Joint(Transform parent, string name, Vector3 position)
        {
            Transform joint = new GameObject(name).transform;
            joint.SetParent(parent, false);
            joint.localPosition = position;
            return joint;
        }

        private static Transform AddPart(Transform parent, string name, Action<Geometry> author)
        {
            if (!MeshCache.TryGetValue(name, out PartMesh part) || part.Mesh == null)
            {
                var geometry = new Geometry();
                author(geometry);
                part = geometry.Create(name);
                MeshCache[name] = part;
            }

            Transform visual = Joint(parent, name, Vector3.zero);
            visual.gameObject.AddComponent<MeshFilter>().sharedMesh = part.Mesh;
            visual.gameObject.AddComponent<MeshRenderer>().sharedMaterials = part.Materials;
            return visual;
        }

        private static void AddQuad(List<int> triangles, int a, int b, int c, int d)
        {
            triangles.Add(a);
            triangles.Add(b);
            triangles.Add(c);
            triangles.Add(a);
            triangles.Add(c);
            triangles.Add(d);
        }

        private sealed class Limb
        {
            public readonly Transform Upper;
            public readonly Transform Lower;
            public readonly Transform End;

            public Limb(Transform parent, string label, Vector3 position)
            {
                Upper = Joint(parent, label + " upper", position);
                Lower = Joint(parent, label + " lower", Vector3.zero);
                End = Joint(parent, label + " endpoint", Vector3.zero);
            }
        }

        private readonly struct Ring
        {
            public readonly float Y;
            public readonly float XRadius;
            public readonly float ZRadius;
            public readonly float X;
            public readonly float Z;

            public Ring(float y, float xRadius, float zRadius, float x = 0, float z = 0)
            {
                Y = y;
                XRadius = xRadius;
                ZRadius = zRadius;
                X = x;
                Z = z;
            }
        }

        private readonly struct PartMesh
        {
            public readonly Mesh Mesh;
            public readonly Material[] Materials;

            public PartMesh(Mesh mesh, Material[] materials)
            {
                Mesh = mesh;
                Materials = materials;
            }
        }

        private sealed class Geometry
        {
            private readonly List<Vector3> vertices = new List<Vector3>();
            private readonly List<Material> materials = new List<Material>();
            private readonly List<List<int>> indices = new List<List<int>>();

            public void Profile(Material material, int sides, params Ring[] profile)
            {
                AddProfile(material, Vector3.zero, Quaternion.identity, sides, profile);
            }

            public void Blob(Material material, Vector3 position, Vector3 size, Quaternion? rotation = null)
            {
                const int bands = 6;
                var profile = new Ring[bands + 1];
                for (int band = 0; band <= bands; band++)
                {
                    float angle = Mathf.Lerp(-1.55f, 1.55f, band / (float)bands);
                    float radius = Mathf.Cos(angle) * 0.5f;
                    profile[band] = new Ring(Mathf.Sin(angle) * size.y * 0.5f, radius * size.x, radius * size.z);
                }

                AddProfile(material, position, rotation ?? Quaternion.identity, 10, profile);
            }

            public void Box(Material material, Vector3 position, Vector3 size, Quaternion rotation)
            {
                Vector3 h = size * 0.5f;
                float bevel = Mathf.Min(h.x, h.y, h.z) * 0.3f;
                int start = vertices.Count;
                for (int band = 0; band < 4; band++)
                {
                    float height = band < 2 ? -h.y : h.y;
                    bool outer = band == 1 || band == 2;
                    if (outer)
                        height += band == 1 ? bevel : -bevel;
                    float x = outer ? h.x : h.x - bevel;
                    float z = outer ? h.z : h.z - bevel;
                    float chamfer = outer ? bevel : bevel * 0.5f;
                    Vector3[] contour =
                    {
                        new Vector3(x, height, -z + chamfer), new Vector3(x, height, z - chamfer),
                        new Vector3(x - chamfer, height, z), new Vector3(-x + chamfer, height, z),
                        new Vector3(-x, height, z - chamfer), new Vector3(-x, height, -z + chamfer),
                        new Vector3(-x + chamfer, height, -z), new Vector3(x - chamfer, height, -z)
                    };
                    foreach (Vector3 point in contour)
                        vertices.Add(position + rotation * point);
                }

                CloseProfile(material, start, 8, 4, position + rotation * new Vector3(0, -h.y, 0),
                    position + rotation * new Vector3(0, h.y, 0));
            }

            public void Seam(Material material, Vector3 start, Vector3 end, float radius)
            {
                Vector3 direction = end - start;
                AddProfile(material, start, Quaternion.FromToRotation(Vector3.up, direction), 7,
                    new[] { new Ring(0, radius, radius), new Ring(direction.magnitude, radius, radius) });
            }

            private void AddProfile(Material material, Vector3 position, Quaternion rotation, int sides, Ring[] profile)
            {
                int start = vertices.Count;
                foreach (Ring ring in profile)
                {
                    for (int side = 0; side < sides; side++)
                    {
                        float angle = side * (2 * Mathf.PI / sides);
                        Vector3 point = new Vector3(ring.X + Mathf.Cos(angle) * ring.XRadius, ring.Y,
                            ring.Z + Mathf.Sin(angle) * ring.ZRadius);
                        vertices.Add(position + rotation * point);
                    }
                }

                Ring bottom = profile[0];
                Ring top = profile[profile.Length - 1];
                CloseProfile(material, start, sides, profile.Length,
                    position + rotation * new Vector3(bottom.X, bottom.Y, bottom.Z),
                    position + rotation * new Vector3(top.X, top.Y, top.Z));
            }

            private void CloseProfile(Material material, int start, int sides, int bands, Vector3 bottom, Vector3 top)
            {
                int materialIndex = materials.IndexOf(material);
                if (materialIndex < 0)
                {
                    materialIndex = materials.Count;
                    materials.Add(material);
                    indices.Add(new List<int>());
                }

                List<int> triangles = indices[materialIndex];
                for (int band = 0; band < bands - 1; band++)
                {
                    for (int side = 0; side < sides; side++)
                    {
                        int index = start + band * sides + side;
                        int next = start + band * sides + (side + 1) % sides;
                        AddQuad(triangles, index, index + sides, next + sides, next);
                    }
                }

                int bottomCenter = vertices.Count;
                vertices.Add(bottom);
                int topCenter = vertices.Count;
                vertices.Add(top);
                int topStart = start + (bands - 1) * sides;
                for (int side = 0; side < sides; side++)
                {
                    int next = (side + 1) % sides;
                    triangles.Add(bottomCenter);
                    triangles.Add(start + side);
                    triangles.Add(start + next);
                    triangles.Add(topCenter);
                    triangles.Add(topStart + next);
                    triangles.Add(topStart + side);
                }
            }

            public PartMesh Create(string name)
            {
                var mesh = new Mesh { name = name, subMeshCount = materials.Count };
                mesh.SetVertices(vertices);
                for (int index = 0; index < materials.Count; index++)
                    mesh.SetTriangles(indices[index], index, false);
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                return new PartMesh(mesh, materials.ToArray());
            }
        }

        private sealed class OutfitPart
        {
            public readonly MeshRenderer Renderer;
            public readonly Material[] Fishing;
            private Material[] riding;

            public OutfitPart(MeshRenderer renderer)
            {
                Renderer = renderer;
                Fishing = renderer.sharedMaterials;
            }

            public Material[] Riding
            {
                get
                {
                    if (riding == null)
                    {
                        riding = new Material[Fishing.Length];
                        for (int index = 0; index < Fishing.Length; index++)
                            riding[index] = paint.RidingMaterial(Fishing[index]);
                    }
                    return riding;
                }
            }
        }

        private sealed class RiderScarf
        {
            private const int Tails = 2;
            private const int Rows = 14;
            private const int Columns = 3;
            private const int Plane = Rows * Columns;
            private readonly Vector3[] vertices = new Vector3[Tails * 2 * Plane];
            private readonly Mesh mesh;
            private float lastTime = float.NegativeInfinity;

            public RiderScarf(Transform parent, Material material)
            {
                var uv = new Vector2[vertices.Length];
                var triangles = new List<int>(Tails * 12 * (Rows - 1) * (Columns - 1));
                for (int tail = 0; tail < Tails; tail++)
                {
                    for (int surface = 0; surface < 2; surface++)
                    {
                        int baseIndex = (tail * 2 + surface) * Plane;
                        for (int row = 0; row < Rows; row++)
                        {
                            for (int column = 0; column < Columns; column++)
                            {
                                int index = baseIndex + row * Columns + column;
                                uv[index] = new Vector2(column * 0.7f, row / (Rows - 1f) * (tail == 0 ? 5.2f : 4.4f));
                                if (row == Rows - 1 || column == Columns - 1)
                                    continue;
                                if (surface == 0)
                                    AddQuad(triangles, index, index + 1, index + 1 + Columns, index + Columns);
                                else
                                    AddQuad(triangles, index, index + Columns, index + 1 + Columns, index + 1);
                            }
                        }
                    }
                }

                mesh = new Mesh { name = "Wind-shaped woven scarf" };
                mesh.MarkDynamic();
                mesh.vertices = vertices;
                mesh.uv = uv;
                mesh.SetTriangles(triangles, 0, false);
                Transform cloth = Joint(parent, "Checkered scarf tails", Vector3.zero);
                cloth.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
                MeshRenderer renderer = cloth.gameObject.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            public void Pose(float time)
            {
                if (lastTime == time)
                    return;

                lastTime = time;
                for (int tail = 0; tail < Tails; tail++)
                {
                    int start = tail * 2 * Plane;
                    float sideways = tail == 0 ? -1 : 1;
                    float length = tail == 0 ? 0.61f : 0.46f;
                    for (int row = 0; row < Rows; row++)
                    {
                        float t = row / (Rows - 1f);
                        float flutter = Mathf.Sin(t * 9.3f - time * 5.2f + tail * 1.1f);
                        float ruffle = Mathf.Sin(t * 18.5f - time * 7.7f + tail * 1.8f);
                        Vector3 center = new Vector3(sideways * (0.021f + t * (0.038f + 0.029f * flutter)),
                            0.397f + t * (0.11f + sideways * 0.07f + 0.065f * flutter + 0.019f * ruffle),
                            -0.076f - length * t);
                        float roll = sideways * 0.32f + t * 0.7f * ruffle;
                        Vector3 across = new Vector3(Mathf.Sin(roll), Mathf.Cos(roll), 0);
                        float width = (tail == 0 ? 0.106f : 0.081f) * Mathf.Lerp(0.61f, 1, Mathf.Sin(t * 2.45f));
                        for (int column = 0; column < Columns; column++)
                        {
                            float edge = column - 1f;
                            Vector3 point = center + across * (width * 0.5f * edge);
                            point.z += 0.025f * Mathf.Pow(t, 12) * edge * edge;
                            point.x += (1 - edge * edge) * t * 0.016f * ruffle;
                            int index = start + row * Columns + column;
                            vertices[index] = point;
                            vertices[index + Plane] = point;
                        }
                    }
                }
                mesh.vertices = vertices;
                mesh.RecalculateNormals();
                mesh.bounds = new Bounds(new Vector3(0, 0.46f, -0.38f), new Vector3(0.46f, 0.56f, 0.76f));
            }

            public void Release()
            {
                UnityEngine.Object.Destroy(mesh);
            }
        }

        private sealed class Palette
        {
            public readonly Material Skin = Make("Warm cedar skin", 200, 132, 92);
            public readonly Material Blush = Make("Burnt ochre skin detail", 156, 81, 57);
            public readonly Material Hair = Make("Chestnut hair", 70, 44, 37);
            public readonly Material Shirt = Make("Oat canvas shirt", 222, 216, 192);
            public readonly Material Jacket = Make("Brick-red fishing vest", 164, 64, 44);
            public readonly Material JacketEdge = Make("Maroon piping", 105, 43, 33);
            public readonly Material Pocket = Make("Terracotta pocket", 201, 94, 56);
            public readonly Material Trousers = Make("Spruce twill waders", 52, 79, 78);
            public readonly Material TrouserSeam = Make("Faded spruce stitch", 79, 107, 103);
            public readonly Material Hat = Make("Golden khaki bucket hat", 197, 157, 87);
            public readonly Material HatEdge = Make("Ochre brim", 123, 88, 54);
            public readonly Material HatBand = Make("Seafoam band", 98, 173, 150);
            public readonly Material Boot = Make("Weathered brown boot", 93, 71, 56);
            public readonly Material BootTrim = Make("Walnut toe cap", 134, 91, 63);
            public readonly Material Graphite = Make("Graphite", 43, 49, 47);
            public readonly Material Brass = Make("Old brass", 206, 155, 74, 0.34f);
            public readonly Material Cork = Make("Cork handle", 171, 117, 63);

            public Material HelmetShell { get; private set; }
            public Material HelmetLining { get; private set; }
            public Material HelmetTrim { get; private set; }
            public Material RidingPocket { get; private set; }
            public Material RidingPiping { get; private set; }
            public Material RidingThread { get; private set; }
            public Material ScarfBand { get; private set; }
            public Material ScarfPale { get; private set; }
            public Material ScarfCloth { get; private set; }

            private Material ridingVest;
            private Material ridingShirt;
            private Material ridingRoll;
            private Material ridingTrousers;
            private Material ridingKnee;
            private Material ridingBoot;
            private Material ridingLeather;

            public void PrepareRiding()
            {
                if (HelmetShell != null)
                    return;

                HelmetShell = Make("Cream enamel", 251, 227, 185);
                HelmetShell.SetFloat("_Glossiness", 0.32f);
                HelmetLining = Make("Dark leather helmet lining", 56, 44, 41);
                HelmetTrim = Make("Olive helmet pinline", 114, 118, 95);
                ridingVest = Make("Burnt-orange riding canvas", 194, 80, 37);
                RidingPiping = Make("Dark rust canvas seams", 127, 49, 26);
                RidingPocket = Make("Copper orange pockets", 222, 112, 51);
                RidingThread = Make("Oat canvas thread", 232, 171, 108);
                ridingShirt = Make("Deep indigo cotton", 38, 62, 87);
                ridingRoll = Make("Indigo turned cuffs", 68, 92, 111);
                ridingTrousers = Make("Olive twill trousers", 103, 113, 67);
                ridingKnee = Make("Light olive fold", 126, 130, 81);
                ridingBoot = Make("Dark brown riding boot", 94, 59, 41);
                ridingLeather = Make("Saddle brown reinforced toe", 140, 88, 56);
                ScarfBand = Make("Dark check scarf binding", 51, 66, 78);
                ScarfPale = Make("Undyed check scarf knot", 217, 219, 197);
                ScarfCloth = Make("Woven gingham riding scarf", 255, 255, 255);
                ScarfCloth.mainTexture = WeaveChecks();
            }

            public Material RidingMaterial(Material original)
            {
                if (original == Shirt) return ridingShirt;
                if (original == Hat) return ridingRoll;
                if (original == Jacket) return ridingVest;
                if (original == JacketEdge) return RidingPiping;
                if (original == Pocket) return RidingPocket;
                if (original == Trousers) return ridingTrousers;
                if (original == TrouserSeam) return ridingKnee;
                if (original == Boot) return ridingBoot;
                if (original == BootTrim) return ridingLeather;
                if (original == HatBand) return RidingThread;
                return original;
            }

            private static Texture2D WeaveChecks()
            {
                const int size = 32;
                var cloth = new Texture2D(size, size, TextureFormat.RGBA32, true)
                {
                    name = "Blue-gray and oatmeal gingham",
                    wrapMode = TextureWrapMode.Repeat,
                    filterMode = FilterMode.Trilinear,
                    anisoLevel = 2
                };
                var texels = new Color32[size * size];
                for (int row = 0; row < size; row++)
                {
                    for (int column = 0; column < size; column++)
                    {
                        bool warp = column >= size / 2;
                        bool weft = row >= size / 2;
                        int grain = ((row + column) % 2) * 7;
                        Color32 color;
                        if (warp && weft)
                            color = new Color32((byte)(39 + grain), (byte)(52 + grain), (byte)(64 + grain), 255);
                        else if (warp || weft)
                            color = new Color32((byte)(115 + grain), (byte)(129 + grain), (byte)(134 + grain), 255);
                        else
                            color = new Color32((byte)(226 + grain), (byte)(224 + grain), (byte)(201 + grain), 255);

                        texels[row * size + column] = color;
                    }
                }
                cloth.SetPixels32(texels);
                cloth.Apply(updateMipmaps: true, makeNoLongerReadable: true);
                return cloth;
            }

            private static Material Make(string name, byte r, byte g, byte b, float metallic = 0)
            {
                Shader shader = WorldArt3D.LitShader;
                var material = new Material(shader) { name = "Fisher · " + name, color = new Color32(r, g, b, 255) };
                if (material.HasProperty("_Glossiness"))
                    material.SetFloat("_Glossiness", metallic > 0 ? 0.28f : 0.08f);
                if (material.HasProperty("_Metallic"))
                    material.SetFloat("_Metallic", metallic);
                return material;
            }
        }
    }
}
