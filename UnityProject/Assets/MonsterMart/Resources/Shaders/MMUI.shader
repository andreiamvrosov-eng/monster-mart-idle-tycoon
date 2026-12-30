// Единый шейдер интерфейса. Панели, буквы и иконки рисуются одним материалом,
// поэтому весь холст собирается в один вызов отрисовки.
//
// Вершина: uv1.w = вид + прозрачность заливки * 0.9
//   0 иконка  : uv0.xy координаты в атласе; uv1.x обесцвечивание; uv2 цвет-накладка (a — сила)
//   1 буква   : uv0.xy координаты в атласе; uv1 = (утолщение, обводка, размытие) в пикселях атласа; uv2 цвет обводки
//   2 панель  : uv0 = (x, y, полуширина, полувысота); uv1 = (скругление, рамка, размытие); uv2 цвет рамки
//   3 кольцо  : uv0 = (x, y, радиус, толщина); uv1.x = заполнение 0..1; uv2 цвет фона кольца
//   4 полосы  : как панель, uv1.y = шаг полос
//   5 точки   : как панель, uv1.y = шаг точек
// Цвет вершины — цвет заливки, его альфа — прозрачность всей группы.
Shader "MonsterMart/UI"
{
    Properties
    {
        [PerRendererData] _MainTex ("Unused", 2D) = "white" {}
        _FontTex ("Font", 2D) = "black" {}
        _IconTex ("Icons", 2D) = "white" {}
        _FontInfo ("Font Info", Vector) = (2048,1024,12,0)
        _ColorMask ("Color Mask", Float) = 15
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="True" }
        Cull Off
        ZWrite Off
        ZTest Always
        Blend One OneMinusSrcAlpha
        ColorMask [_ColorMask]
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float4 color : COLOR;
                float4 uv : TEXCOORD0;
                float4 p : TEXCOORD1;
                float4 q : TEXCOORD2;
            };
            struct v2f
            {
                float4 pos : SV_POSITION;
                float4 color : COLOR;
                float4 uv : TEXCOORD0;
                float4 p : TEXCOORD1;
                float4 q : TEXCOORD2;
                float2 local : TEXCOORD3;
            };
            sampler2D _FontTex;
            sampler2D _IconTex;
            float4 _FontInfo;
            float4 _ClipRect;

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.local = v.vertex.xy;
                o.color = v.color;
                o.uv = v.uv;
                o.p = v.p;
                o.q = v.q;
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                // Небольшой запас: на краях градиента интерполяция даёт 1.99999 вместо 2.
                float kind = floor(i.p.w + 0.02);
                float fillA = saturate((i.p.w - kind) / 0.9);
                float4 icon = tex2D(_IconTex, i.uv.xy);
                float glyph = tex2D(_FontTex, i.uv.xy).r;
                float unit = max(length(float2(ddx(i.uv.x), ddy(i.uv.x))), 0.0000001);
                float3 rgb = i.color.rgb;
                float a = fillA;
                if (kind < 0.5)
                {
                    float grey = dot(icon.rgb, float3(0.30, 0.59, 0.11));
                    rgb = lerp(icon.rgb, float3(grey, grey, grey), i.p.x) * i.color.rgb;
                    rgb = lerp(rgb, i.q.rgb, i.q.a);
                    a = icon.a * fillA;
                }
                else if (kind < 1.5)
                {
                    float texels = unit * _FontInfo.x;
                    float d = (glyph - 0.5) * _FontInfo.z + i.p.x;
                    float soft = max(texels, i.p.z);
                    float face = saturate(d / soft + 0.5);
                    float edge = saturate((d + i.p.y) / soft + 0.5);
                    float fa = face * fillA;
                    float ea = edge * i.q.a * step(0.001, i.p.y);
                    a = fa + ea * (1.0 - face);
                    rgb = (i.color.rgb * fa + i.q.rgb * (ea * (1.0 - face))) / max(a, 0.0001);
                }
                else if (kind > 2.5 && kind < 3.5)
                {
                    float r = length(i.uv.xy);
                    float d = abs(r - i.uv.z) - i.uv.w * 0.5;
                    float turn = frac(atan2(i.uv.x, i.uv.y) * 0.15915494 + 1.0);
                    float on = saturate((i.p.x - turn) * 6.2831853 * r / unit + 0.5) * step(0.0005, i.p.x);
                    a = lerp(i.q.a, fillA, on);
                    rgb = lerp(i.q.rgb, i.color.rgb, on);
                    a *= saturate(0.5 - d / unit);
                }
                else
                {
                    float2 corner = abs(i.uv.xy) - i.uv.zw + float2(i.p.x, i.p.x);
                    float d = length(max(corner, float2(0.0, 0.0))) + min(max(corner.x, corner.y), 0.0) - i.p.x;
                    float outer = saturate(0.5 - d / unit);
                    if (kind < 2.5)
                    {
                        float inner = saturate(0.5 - (d + i.p.y) / unit) ;
                        inner = lerp(1.0, inner, step(0.001, i.p.y));
                        a = lerp(i.q.a, fillA, inner);
                        rgb = lerp(i.q.rgb * i.q.a, i.color.rgb * fillA, inner) / max(a, 0.0001);
                        float blur = saturate(0.5 - d / max(i.p.z * 2.0, 0.001));
                        blur = blur * blur * (3.0 - 2.0 * blur);
                        outer = lerp(outer, blur, step(0.001, i.p.z));
                    }
                    else if (kind < 4.5)
                    {
                        float wave = abs(frac((i.uv.x + i.uv.y * 0.7) / i.p.y - _Time.y * 0.6) - 0.5) * 2.0;
                        a *= saturate((wave - 0.5) * i.p.y * 0.5 / unit + 0.5);
                    }
                    else
                    {
                        float2 cell = i.uv.xy / i.p.y;
                        cell.x += floor(cell.y) * 0.5;
                        a *= saturate(0.5 - (length(frac(cell) - float2(0.5, 0.5)) - 0.13) * i.p.y / unit);
                    }
                    a *= outer;
                }
                a *= i.color.a;
#ifdef UNITY_UI_CLIP_RECT
                a *= UnityGet2DClipping(i.local, _ClipRect);
#endif
                return float4(rgb * a, a);
            }
            ENDCG
        }
    }
}
