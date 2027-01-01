Shader "Janbaz/Simple"
{
    Properties { _Color ("Color", Color) = (1,1,1,1) _Glow ("Glow", Float) = 0 }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            fixed4 _Color;
            float _Glow;
            float _JDay;      // 0 = night, 1 = noon (set by World.cs)
            fixed4 _JSky;
            struct v2f { float4 pos : SV_POSITION; float3 normal : TEXCOORD0; float depth : TEXCOORD1; };
            v2f vert(appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.depth = -UnityObjectToViewPos(v.vertex).z;
                return o;
            }
            fixed4 frag(v2f i) : SV_Target
            {
                float light = 0.55 + 0.5 * saturate(dot(normalize(i.normal), normalize(float3(0.4, 0.9, 0.25))));
                float fog = saturate((i.depth - 80.0) / 170.0);
                float3 lit = _Color.rgb * light * lerp(float3(0.28, 0.32, 0.48), float3(1, 1, 1), _JDay);
                lit = lerp(lit, _Color.rgb, _Glow * (1 - _JDay));
                return fixed4(lerp(lit, _JSky.rgb, fog), 1);
            }
            ENDCG
        }
    }
}
