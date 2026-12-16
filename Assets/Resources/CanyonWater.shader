Shader "Canyon/Water"
{
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"

            struct Varyings
            {
                float4 position : SV_POSITION;
                float3 world : TEXCOORD0;
                UNITY_FOG_COORDS(1)
            };

            Varyings vert(float4 vertex : POSITION)
            {
                Varyings v;
                v.position = UnityObjectToClipPos(vertex);
                v.world = mul(unity_ObjectToWorld, vertex).xyz;
                UNITY_TRANSFER_FOG(v, v.position);
                return v;
            }

            half4 frag(Varyings v) : SV_Target
            {
                float2 p = v.world.xz;
                float phase = p.y * 2.4 + sin(p.x * 0.75 + p.y * 0.3) * 1.8;
                float waves = sin(phase - _Time.y * 1.6) * 0.5 + 0.5;
                // Блики на гребнях ряби.
                float glint = pow(waves, 18) * (0.55 + 0.45 * sin(p.x * 1.7 + p.y * 0.6));
                float grazing = 1 - saturate(normalize(_WorldSpaceCameraPos - v.world).y);
                half4 color = half4(lerp(float3(0.035, 0.15, 0.19), float3(0.22, 0.25, 0.42), grazing)
                    + glint * float3(0.12, 0.20, 0.29), 1);
                UNITY_APPLY_FOG(v.fogCoord, color);
                return color;
            }
            ENDCG
        }
    }
}
