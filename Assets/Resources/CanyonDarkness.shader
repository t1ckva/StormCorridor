Shader "Canyon/Darkness"
{
    Properties { _Opacity ("Opacity", Range(0, 1)) = 0 }
    SubShader
    {
        Tags { "Queue" = "Overlay" "RenderType" = "Transparent" }
        // Затемнение поверх всего вида из кабины.
        Cull Off ZTest Always ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"
            float _Opacity;

            half4 frag(v2f_img i) : SV_Target
            {
                return half4(0, 0, 0, _Opacity);
            }
            ENDCG
        }
    }
}
