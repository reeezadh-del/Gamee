Shader "Janbaz/Simple"
{
    Properties { _Color ("Color", Color) = (1,1,1,1) }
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
                return fixed4(lerp(_Color.rgb * light, float3(0.55, 0.74, 0.92), fog), 1);
            }
            ENDCG
        }
    }
}
