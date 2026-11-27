Shader "VanCan/Scene Lit"
{
    Properties
    {
        _Color ("Tint", Color) = (1,1,1,1)
        _MainTex ("Texture", 2D) = "white" {}
        _EmissionColor ("Emission", Color) = (0,0,0,0)
        _Glossiness ("Smoothness", Range(0,1)) = .15
        _Metallic ("Metallic", Range(0,1)) = 0
        _SurfaceDetail ("Terrain Detail", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            #include "AutoLight.cginc"

            sampler2D _MainTex;
            float4 _MainTex_ST;
            half4 _Color, _EmissionColor;
            half _Glossiness, _Metallic, _SurfaceDetail;
            half4 _VanCanSkyLight, _VanCanGroundLight, _VanCanFill;
            float4 _VanCanFillDirection;

            struct Varyings
            {
                float4 pos : SV_POSITION;
                half3 normal : TEXCOORD0;
                float3 worldPosition : TEXCOORD1;
                float2 uv : TEXCOORD2;
                SHADOW_COORDS(3)
                UNITY_FOG_COORDS(4)
            };

            Varyings Vert(appdata_base v)
            {
                Varyings o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.worldPosition = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.uv = TRANSFORM_TEX(v.texcoord, _MainTex);
                TRANSFER_SHADOW(o);
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                half3 normal = normalize(i.normal);
                half3 lightDir = normalize(_WorldSpaceLightPos0.xyz);
                half3 baseColor = tex2D(_MainTex, i.uv).rgb * _Color.rgb;
                float2 ground = i.worldPosition.xz;
                half patch = sin(ground.x * 2.9 + sin(ground.y * 2.4)) * sin(ground.y * 2.1 - ground.x * .9);
                half fleck = sin(ground.x * 39.0 + ground.y * 77.0) * sin(ground.y * 38.0 - ground.x * 29.0);
                baseColor *= 1 + _SurfaceDetail * (patch * .12 + fleck * .045) * saturate(normal.y);
                half shadow = SHADOW_ATTENUATION(i);
                half diffuse = saturate(dot(normal, lightDir));
                half skyFacing = normal.y * .5 + .5;
                half3 indirect = lerp(_VanCanGroundLight.rgb, _VanCanSkyLight.rgb, skyFacing);
                half3 fill = _VanCanFill.rgb * saturate(dot(normal, _VanCanFillDirection.xyz));
                half3 halfDir = normalize(lightDir + normalize(_WorldSpaceCameraPos.xyz - i.worldPosition));
                half spec = pow(saturate(dot(normal, halfDir)), lerp(8, 44, _Glossiness));
                spec *= shadow * diffuse * _Glossiness * .56;
                half3 color = baseColor * (indirect + fill + _LightColor0.rgb * diffuse * shadow * .72);
                color += spec * lerp(half3(1,1,1), baseColor, _Metallic) * _LightColor0.rgb;
                half4 result = half4(color + _EmissionColor.rgb, 1);
                UNITY_APPLY_FOG(i.fogCoord, result);
                return result;
            }
            ENDCG
        }
        Pass
        {
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On ZTest LEqual
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_shadowcaster
            #include "UnityCG.cginc"

            struct Varyings { V2F_SHADOW_CASTER; };
            Varyings Vert(appdata_base v)
            {
                Varyings o;
                TRANSFER_SHADOW_CASTER_NORMALOFFSET(o);
                return o;
            }
            float4 Frag(Varyings i) : SV_Target { SHADOW_CASTER_FRAGMENT(i) }
            ENDCG
        }
    }
    Fallback Off
}
