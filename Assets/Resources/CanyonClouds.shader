Shader "Canyon/Clouds"
{
    Properties
    {
        _Horizon ("Horizon", Color) = (0.157, 0.137, 0.267, 1)
        _Storm ("Storm", Range(0, 1)) = 0
        _Flash ("Flash", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            float4 _Horizon;
            float _Storm, _Flash;

            struct Varyings { float4 position : SV_POSITION; float3 ray : TEXCOORD0; };

            Varyings vert(float4 vertex : POSITION)
            {
                Varyings v;
                v.position = UnityObjectToClipPos(vertex);
                v.ray = vertex.xyz;
                return v;
            }

            float Hash(float2 p)
            {
                return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453);
            }

            float Noise(float2 p)
            {
                float2 cell = floor(p);
                float2 f = frac(p);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(Hash(cell), Hash(cell + float2(1, 0)), f.x),
                    lerp(Hash(cell + float2(0, 1)), Hash(cell + 1), f.x), f.y);
            }

            float Billows(float2 p)
            {
                return Noise(p) * 0.54 + Noise(p * 2.03 + 9) * 0.26 +
                    Noise(p * 4.07 - 12) * 0.13 + Noise(p * 8.15 + 23) * 0.07;
            }

            half4 frag(Varyings v) : SV_Target
            {
                float3 ray = normalize(v.ray);
                float height = max(0, ray.y);
                float3 sky = lerp(_Horizon.rgb, float3(0.055, 0.070, 0.16), smoothstep(0, 0.70, height));
                float2 p = ray.xz / (0.32 + height) * float2(3.1, 5.2);
                p.x += _Time.y * 0.026;
                // Дальний слой за низкими тучами.
                float highLayer = smoothstep(0.44, 0.73, Billows(p * 0.74 - 17));
                sky = lerp(sky, float3(0.29, 0.27, 0.42), highLayer * smoothstep(0.02, 0.19, height) * 0.68);

                float cloud = Billows(p + float2(4, 8));
                float coverage = smoothstep(0.38 - _Storm * 0.09, 0.58 - _Storm * 0.07, cloud);
                float rim = saturate((cloud - Billows(p + float2(0.15, -0.23) + float2(4, 8))) * 4 + 0.23);
                float3 cloudColor = lerp(float3(0.085, 0.10, 0.22), float3(0.43, 0.39, 0.57), rim);
                cloudColor = lerp(cloudColor, float3(0.13, 0.085, 0.21), _Storm * 0.35);
                cloudColor += float3(0.24, 0.18, 0.37) * _Flash;
                return half4(lerp(sky, cloudColor, coverage * smoothstep(0.01, 0.15, height)), 1);
            }
            ENDCG
        }
    }
}
