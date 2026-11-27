Shader "VanCan/Scene Flat"
{
    Properties
    {
        _Color ("Tint", Color) = (1,1,1,1)
        _MainTex ("Texture", 2D) = "white" {}
        _WaterMotion ("Water Motion", Range(0, .02)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _MainTex_ST;
            half4 _Color;
            float _WaterMotion, _VanCanMotionTime;
            struct Varyings
            {
                float4 clip : SV_POSITION;
                float2 uv : TEXCOORD0;
                UNITY_FOG_COORDS(1)
            };
            Varyings Vert(appdata_base v)
            {
                Varyings o;
                o.clip = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.texcoord, _MainTex);
                UNITY_TRANSFER_FOG(o, o.clip);
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float2 uv = i.uv;
                uv.x += sin(uv.y * 18 + _VanCanMotionTime * .38) * _WaterMotion;
                uv.y += sin(uv.x * 12 - _VanCanMotionTime * .30) * _WaterMotion * .48;
                half4 result = tex2D(_MainTex, saturate(uv)) * _Color;
                UNITY_APPLY_FOG(i.fogCoord, result);
                return result;
            }
            ENDCG
        }
    }
    Fallback Off
}
