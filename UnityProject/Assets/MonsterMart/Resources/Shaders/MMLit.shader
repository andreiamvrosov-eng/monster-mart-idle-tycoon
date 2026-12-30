Shader "MonsterMart/Lit"
{
    Properties
    {
        _MainTex ("Albedo", 2D) = "white" {}
        _Tint ("Tint", Color) = (1,1,1,1)
        _Add ("Flash", Color) = (0,0,0,0)
        _Emission ("Emission", Float) = 1
        _Fade ("Dither Fade", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Cull Back
            ZWrite On
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile _ MM_LOW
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
                float3 wpos : TEXCOORD2;
            };
            sampler2D _MainTex;
            float4 _MainTex_ST;
            float4 _Tint;
            float4 _Add;
            float _Emission;

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.wpos = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1.0)).xyz;
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.color = v.color;
                o.uv = float4(TRANSFORM_TEX(v.uv, _MainTex), v.uv.zw);
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float3 albedo = i.color.rgb * _Tint.rgb * tex2D(_MainTex, i.uv.xy).rgb;
                float3 color = MMShade(albedo, i.color.a, i.uv.z, normalize(i.normal), i.wpos);
                float glow = i.uv.w * 4.0 * _Emission;
                color = lerp(color, albedo, saturate(glow)) + albedo * max(glow - 1.0, 0.0);
                color += _Add.rgb;
                color = lerp(color, _MMFogCol.rgb, MMFog(i.wpos));
                return float4(color, 1.0);
            }
            ENDCG
        }
    }
}
