Shader "Janbaz/Simple"
{
    Properties { _MainTex ("Texture", 2D) = "white" {} _Color ("Color", Color) = (1,1,1,1) _Glow ("Glow", Float) = 0 _Fog ("Fog", Float) = 1 }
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
            float _Fog;
            float _JDay;      // 0 = night, 1 = noon (set by World.cs)
            fixed4 _JSky;
            struct v2f { float4 pos : SV_POSITION; float3 normal : TEXCOORD0; float depth : TEXCOORD1; float height : TEXCOORD2; float2 uv : TEXCOORD3; };
            sampler2D _MainTex;
            float4 _MainTex_ST;
            v2f vert(appdata_base v)
            {
                v2f o;
                o.uv = TRANSFORM_TEX(v.texcoord, _MainTex);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.depth = -UnityObjectToViewPos(v.vertex).z;
                o.height = mul(unity_ObjectToWorld, v.vertex).y;
                return o;
            }
            fixed4 frag(v2f i) : SV_Target
            {
                float3 n = normalize(i.normal);
                // sky light from above, warm sun, darker near the ground on walls
                float sun = saturate(dot(n, normalize(float3(0.4, 0.8, 0.25))));
                float light = 0.48 + 0.12 * n.y + 0.5 * sun;
                light *= lerp(1.0, lerp(0.72, 1.0, saturate(i.height / 3.0)), 1.0 - abs(n.y));
                float fog = saturate((i.depth - 80.0) / 170.0) * _Fog;
                float3 day = lerp(float3(1.12, 0.82, 0.62), float3(1.03, 1.01, 0.96), saturate(_JDay * 1.6 - 0.6));
                float3 surface = _Color.rgb * tex2D(_MainTex, i.uv).rgb;
                float3 lit = surface * light * lerp(float3(0.28, 0.32, 0.48), day, _JDay);
                lit = lerp(lit, surface, _Glow * (1 - _JDay));
                return fixed4(lerp(lit, _JSky.rgb, fog), 1);
            }
            ENDCG
        }
    }
}
