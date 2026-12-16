Shader "Canyon/Portal"
{
    SubShader
    {
        Tags { "Queue" = "Geometry" "RenderType" = "Opaque" }
        // Поверхность закрывает просвет за порталом.
        Cull Off ZWrite On
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct Vertex { float4 position : POSITION; float2 uv : TEXCOORD0; };
            struct Pixel { float4 position : SV_POSITION; float2 uv : TEXCOORD0; };
            Pixel vert(Vertex v)
            {
                Pixel o;
                o.position = UnityObjectToClipPos(v.position);
                o.uv = v.uv * 2 - 1;
                return o;
            }
            half4 frag(Pixel i) : SV_Target
            {
                float r = length(i.uv) * (37.0 / 30.0);
                float angle = atan2(i.uv.y, i.uv.x);
                float wave = pow(0.5 + 0.5 * cos(angle * 5 - r * 18 + _Time.y * 3.2), 3);
                float rim = exp(-abs(r - 0.995) * 54);
                float inner = exp(-abs(r - 0.87) * 26);
                float inside = 1 - smoothstep(0.96, 1.02, r);
                half3 outside = half3(0.075, 0.047, 0.16) + inner * half3(0.22, 0.11, 0.38);
                half3 vortex = lerp(half3(0.16, 0.09, 0.42), half3(0.23, 0.55, 0.92), wave * saturate(r * 1.4));
                vortex += exp(-r * 9) * half3(0.20, 0.20, 0.43);
                half3 color = lerp(outside, vortex, inside) + half3(0.48, 0.82, 1) * saturate(rim + inner * 0.25);
                return half4(color, 1);
            }
            ENDCG
        }
    }
}
