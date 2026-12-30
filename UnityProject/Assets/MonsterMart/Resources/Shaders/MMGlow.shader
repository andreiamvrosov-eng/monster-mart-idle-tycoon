Shader "MonsterMart/Glow"
{
    Properties
    {
        _MainTex ("Mask", 2D) = "white" {}
        _Tint ("Tint", Color) = (1,1,1,1)
        _Emission ("Intensity", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent+20" }
        Pass
        {
            Cull Back
            ZWrite Off
            Blend SrcAlpha One
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "MMCommon.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float4 color : COLOR;
                float4 uv : TEXCOORD0;
            };
            struct v2f
            {
                float4 pos : SV_POSITION;
                float4 color : COLOR;
                float4 uv : TEXCOORD0;
                float3 normal : TEXCOORD1;
            };
            sampler2D _MainTex;
            float4 _MainTex_ST;
            float4 _Tint;
            float _Emission;

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                float3 wpos = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1.0)).xyz;
                o.color = v.color * _Tint;
                o.color.a = o.color.a * _Emission * (1.0 - MMFog(wpos));
                o.uv = float4(TRANSFORM_TEX(v.uv, _MainTex), v.uv.zw);
                o.normal = UnityObjectToWorldNormal(v.normal);
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float4 t = tex2D(_MainTex, i.uv.xy);
                // uv.z: 1 — ореол, гаснет к краям силуэта; 0.5 — плёнка мыльного пузыря, видна у края; 0 — ровный свет.
                float facing = saturate(dot(normalize(i.normal), _MMViewDir.xyz));
                float rim = 1.0 - facing;
                float shell = i.uv.z > 0.75 ? facing * facing * facing : (i.uv.z > 0.25 ? 0.10 + rim * rim : 1.0);
                return float4(i.color.rgb * t.rgb, i.color.a * t.a * shell);
            }
            ENDCG
        }
    }
}
