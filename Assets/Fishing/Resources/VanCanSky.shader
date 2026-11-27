Shader "VanCan/Atmosphere"
{
    Properties
    {
        _Top ("Zenith", Color) = (0.04, 0.16, 0.27, 1)
        _Horizon ("Horizon", Color) = (0.74, 0.48, 0.27, 1)
        _Ground ("Below Horizon", Color) = (0.54, 0.44, 0.37, 1)
        _SunColor ("Sun", Color) = (1, .8, .4, 1)
        _SunDirection ("Sun Direction", Vector) = (.36,.24,.9,0)
        _Night ("Night", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"

            half4 _Top, _Horizon, _Ground, _SunColor;
            float4 _SunDirection;
            half _Night;

            struct Varyings { float4 clip : SV_POSITION; float3 direction : TEXCOORD0; };

            Varyings Vert(float4 vertex : POSITION)
            {
                Varyings o;
                o.clip = UnityObjectToClipPos(vertex);
                o.direction = vertex.xyz;
                return o;
            }

            float Hash(float2 p)
            {
                return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453);
            }

            float Noise(float2 p)
            {
                float2 cell = floor(p);
                float2 t = frac(p);
                t = t * t * (3.0 - 2.0 * t);
                return lerp(lerp(Hash(cell), Hash(cell + float2(1,0)), t.x),
                            lerp(Hash(cell + float2(0,1)), Hash(cell + 1), t.x), t.y);
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float3 d = normalize(i.direction);
                half3 sky = lerp(_Horizon.rgb, _Top.rgb, smoothstep(-.04,.60,d.y));
                sky = lerp(sky, _Ground.rgb, smoothstep(.02,.48,-d.y));
                float2 clouds = float2(d.x*5.0 + d.z*2.2, d.y*37.0 + d.z*4.0);
                half cloud = smoothstep(.59,.82, Noise(clouds)*.72 + Noise(clouds * 2.07)*.28);
                cloud *= smoothstep(.015,.085,d.y) * (1-smoothstep(.24,.62,d.y));
                sky = lerp(sky, lerp(_SunColor.rgb, _Horizon.rgb, .48), cloud * lerp(.36,.14,_Night));

                float sun = saturate(dot(d, normalize(_SunDirection.xyz)));
                sky = lerp(sky, _SunColor.rgb, pow(sun, 28.0) * lerp(.29,.12,_Night));
                sky = lerp(sky, _SunColor.rgb, smoothstep(.9984,.99883,sun));

                float2 starGrid = float2(atan2(d.x,d.z) * 94.0, d.y * 129.0);
                float star = step(.987, Hash(floor(starGrid))) * (1-smoothstep(.05,.22,length(frac(starGrid)-.5)));
                sky += star * _Night * smoothstep(.06,.50,d.y) * .63;
                return half4(sky, 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
