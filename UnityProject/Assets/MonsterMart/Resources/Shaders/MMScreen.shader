// Экран с пиксельной картинкой: лицо Байта, лицо робота-покупателя, дисплей кассы.
// _Cell: смещение и размер кадра в атласе. Свечение экрана не зависит от освещения.
Shader "MonsterMart/Screen"
{
    Properties
    {
        _MainTex ("Atlas", 2D) = "black" {}
        _Cell ("Cell", Vector) = (0,0,1,1)
        _Tint ("Pixel Color", Color) = (0.45,1,0.34,1)
        _Back ("Screen Color", Color) = (0.05,0.03,0.12,1)
        _Pixels ("Pixels", Vector) = (24,16,0,0)
        _Emission ("Brightness", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry+1" }
        Pass
        {
            Cull Back
            ZWrite On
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
                float4 uv : TEXCOORD0;
                float3 normal : TEXCOORD1;
                float3 wpos : TEXCOORD2;
            };
            sampler2D _MainTex;
            float4 _Cell;
            float4 _Tint;
            float4 _Back;
            float4 _Pixels;
            float _Emission;

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.wpos = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1.0)).xyz;
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.uv = v.uv;
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float2 grid = i.uv.xy * _Pixels.xy;
                float2 cell = (floor(grid) + 0.5) / _Pixels.xy;
                float on = tex2D(_MainTex, _Cell.xy + cell * _Cell.zw).r;
                float2 f = abs(frac(grid) - 0.5);
                float edge = 1.0 - smoothstep(0.36, 0.5, max(f.x, f.y)) * 0.55;
                float soft = tex2D(_MainTex, _Cell.xy + i.uv.xy * _Cell.zw).g;
                float3 color = _Back.rgb + _Tint.rgb * (soft * 0.35 * _Emission);
                color = lerp(color, _Tint.rgb * _Emission, on * edge);
                float3 n = normalize(i.normal);
                float3 h = normalize(_MMKeyDir.xyz + _MMViewDir.xyz);
                color += _MMKeyCol.rgb * (pow(saturate(dot(n, h)), 60.0) * 0.8);
                float fresnel = 1.0 - saturate(dot(n, _MMViewDir.xyz));
                color += _MMRim.rgb * (fresnel * fresnel * fresnel * 0.6);
                color = lerp(color, _MMFogCol.rgb, MMFog(i.wpos));
                return float4(color, 1.0);
            }
            ENDCG
        }
    }
}
