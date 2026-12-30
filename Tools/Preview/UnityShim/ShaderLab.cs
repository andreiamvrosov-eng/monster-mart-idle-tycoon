// Разбор настоящих .shader файлов игры и перевод CG → GLSL ES 3.00.
// Поддерживается подмножество, которым пользуются шейдеры Monster Mart.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace UnityEngine
{
    internal enum PropKind { Float, Vector, Texture }
    internal struct ShaderProp { public string name; public PropKind kind; public Vector4 value; public string texture; }
    internal struct StateValue { public float constant; public string property; public float Get(Material m) => property == null ? constant : m.GetFloat(property); }
    internal sealed class ShaderPass
    {
        public string cg = "", vertex, fragment;
        public StateValue cull = K(2), zwrite = K(1), ztest = K(4), srcRGB = K(1), dstRGB = K(0), srcA = K(1), dstA = K(0), blendOp = K(0), colorMask = K(15);
        public bool blend;
        public readonly List<string> keywords = new List<string>();
        public readonly Dictionary<string, GpuProgram> variants = new Dictionary<string, GpuProgram>();
        internal static StateValue K(float v) => new StateValue { constant = v };
        public ShaderPass Clone() { var p = (ShaderPass)MemberwiseClone(); return new ShaderPass { cull = p.cull, zwrite = p.zwrite, ztest = p.ztest, srcRGB = p.srcRGB, dstRGB = p.dstRGB, srcA = p.srcA, dstA = p.dstA, blendOp = p.blendOp, colorMask = p.colorMask, blend = p.blend }; }
    }

    internal sealed class GpuUniform { public string name; public int id; public char type; public int count; public int index; }
    internal sealed class GpuProgram { public int handle; public GpuUniform[] uniforms; public int oldFrame = -1; public GpuUniform objectToWorld, bones, canvasColor; public bool skinned; }

    internal static class ShaderLab
    {
        private static readonly Dictionary<string, float> s_Blend = new Dictionary<string, float> { ["Zero"] = 0, ["One"] = 1, ["DstColor"] = 2, ["SrcColor"] = 3, ["OneMinusDstColor"] = 4, ["SrcAlpha"] = 5, ["OneMinusSrcColor"] = 6, ["DstAlpha"] = 7, ["OneMinusDstAlpha"] = 8, ["SrcAlphaSaturate"] = 9, ["OneMinusSrcAlpha"] = 10 };
        private static readonly Dictionary<string, float> s_Cull = new Dictionary<string, float> { ["Off"] = 0, ["Front"] = 1, ["Back"] = 2 };
        private static readonly Dictionary<string, float> s_Test = new Dictionary<string, float> { ["Disabled"] = 0, ["Never"] = 1, ["Less"] = 2, ["Equal"] = 3, ["LEqual"] = 4, ["Greater"] = 5, ["NotEqual"] = 6, ["GEqual"] = 7, ["Always"] = 8 };
        private static readonly Dictionary<string, float> s_On = new Dictionary<string, float> { ["Off"] = 0, ["On"] = 1 };

        private static string Block(string s, int open, out int end)
        {
            int depth = 0; for (int i = open; i < s.Length; i++) { if (s[i] == '{') depth++; else if (s[i] == '}' && --depth == 0) { end = i + 1; return s.Substring(open + 1, i - open - 1); } }
            throw new Exception("Шейдер: не закрыта скобка");
        }
        private static string StripComments(string s) => Regex.Replace(Regex.Replace(s, @"/\*.*?\*/", "", RegexOptions.Singleline), @"//[^\n]*", "");

        internal static void Parse(Shader shader, string source)
        {
            string s = StripComments(source);
            Match m = Regex.Match(s, "Shader\\s+\"([^\"]+)\"\\s*\\{"); shader.name = m.Groups[1].Value;
            string body = Block(s, m.Index + m.Length - 1, out _);
            Match pm = Regex.Match(body, @"\bProperties\s*\{");
            if (pm.Success) ParseProps(shader, Block(body, pm.Index + pm.Length - 1, out _));
            Match sm = Regex.Match(body, @"\bSubShader\s*\{"); string sub = Block(body, sm.Index + sm.Length - 1, out _);
            var common = new ShaderPass(); var passes = new List<(string text, int at)>();
            string head = sub; int cursor = 0; var outside = new StringBuilder();
            string shared = "";
            Match inc = Regex.Match(sub, @"\bCGINCLUDE\b(.*?)\bENDCG\b", RegexOptions.Singleline); if (inc.Success) { shared = inc.Groups[1].Value; sub = sub.Remove(inc.Index, inc.Length); }
            foreach (Match p in Regex.Matches(sub, @"\bPass\s*\{")) { if (p.Index < cursor) continue; outside.Append(sub, cursor, p.Index - cursor); string t = Block(sub, p.Index + p.Length - 1, out int e); passes.Add((t, p.Index)); cursor = e; }
            outside.Append(sub, cursor, sub.Length - cursor); head = outside.ToString();
            Match q = Regex.Match(head, "\"Queue\"\\s*=\\s*\"(\\w+)\\s*([+-]\\s*\\d+)?\""); shader.renderQueue = 2000;
            if (q.Success) { int b = q.Groups[1].Value switch { "Background" => 1000, "Geometry" => 2000, "AlphaTest" => 2450, "Transparent" => 3000, "Overlay" => 4000, _ => 2000 }; if (q.Groups[2].Success) b += int.Parse(q.Groups[2].Value.Replace(" ", "")); shader.renderQueue = b; }
            ParseState(common, head);
            foreach (var (text, _) in passes)
            {
                ShaderPass pass = common.Clone(); Match cg = Regex.Match(text, @"\bCGPROGRAM\b(.*?)\bENDCG\b", RegexOptions.Singleline);
                ParseState(pass, cg.Success ? text.Remove(cg.Index, cg.Length) : text);
                pass.cg = shared + "\n" + cg.Groups[1].Value;
                pass.vertex = Regex.Match(pass.cg, @"#pragma\s+vertex\s+(\w+)").Groups[1].Value; pass.fragment = Regex.Match(pass.cg, @"#pragma\s+fragment\s+(\w+)").Groups[1].Value;
                foreach (Match k in Regex.Matches(pass.cg, @"#pragma\s+(?:multi_compile|shader_feature)\w*([^\n]*)")) foreach (string w in k.Groups[1].Value.Split(new[] { ' ', '\t', '\r' }, StringSplitOptions.RemoveEmptyEntries)) if (w.Trim('_').Length > 0) pass.keywords.Add(w);
                shader.passes.Add(pass);
            }
        }

        private static void ParseProps(Shader shader, string text)
        {
            foreach (Match m in Regex.Matches(text, "(?:\\[[^\\]]*\\]\\s*)*(\\w+)\\s*\\(\\s*\"[^\"]*\"\\s*,\\s*([^=]+?)\\)\\s*=\\s*(\"[^\"]*\"\\s*\\{[^}]*\\}|\\([^)]*\\)|[-\\d.eE]+)"))
            {
                string name = m.Groups[1].Value, type = m.Groups[2].Value.Trim(), val = m.Groups[3].Value; var p = new ShaderProp { name = name };
                if (val[0] == '"') { p.kind = PropKind.Texture; p.texture = val.Substring(1, val.IndexOf('"', 1) - 1); }
                else if (val[0] == '(') { p.kind = PropKind.Vector; float[] f = val.Trim('(', ')').Split(',').Select(x => float.Parse(x, CultureInfo.InvariantCulture)).ToArray(); p.value = new Vector4(f[0], f[1], f[2], f.Length > 3 ? f[3] : 0); }
                else { p.kind = PropKind.Float; p.value = new Vector4(float.Parse(val, CultureInfo.InvariantCulture), 0, 0, 0); }
                shader.props[Shader.PropertyToID(name)] = p; _ = type;
            }
        }

        private static StateValue Value(string t, Dictionary<string, float> names) { t = t.Trim(); if (t.StartsWith("[")) return new StateValue { property = t.Trim('[', ']') }; return ShaderPass.K(names.TryGetValue(t, out float v) ? v : float.Parse(t, CultureInfo.InvariantCulture)); }
        private static void ParseState(ShaderPass p, string t)
        {
            t = Regex.Replace(t, @"\bTags\s*\{[^}]*\}", ""); const string V = @"(\[\w+\]|\w+)"; Match m;
            if ((m = Regex.Match(t, @"\bCull\s+" + V)).Success) p.cull = Value(m.Groups[1].Value, s_Cull);
            if ((m = Regex.Match(t, @"\bZWrite\s+" + V)).Success) p.zwrite = Value(m.Groups[1].Value, s_On);
            if ((m = Regex.Match(t, @"\bZTest\s+" + V)).Success) p.ztest = Value(m.Groups[1].Value, s_Test);
            if ((m = Regex.Match(t, @"\bColorMask\s+(\[\w+\]|\w+)")).Success) { string c = m.Groups[1].Value; p.colorMask = c.StartsWith("[") ? Value(c, s_On) : ShaderPass.K(c == "0" ? 0 : (c.Contains('R') ? 8 : 0) | (c.Contains('G') ? 4 : 0) | (c.Contains('B') ? 2 : 0) | (c.Contains('A') ? 1 : 0)); }
            if (Regex.IsMatch(t, @"\bBlend\s+Off")) p.blend = false;
            else if ((m = Regex.Match(t, @"\bBlend\s+" + V + @"\s+" + V + @"(?:\s*,\s*" + V + @"\s+" + V + ")?")).Success)
            {
                p.blend = true; p.srcRGB = Value(m.Groups[1].Value, s_Blend); p.dstRGB = Value(m.Groups[2].Value, s_Blend);
                p.srcA = m.Groups[3].Success ? Value(m.Groups[3].Value, s_Blend) : p.srcRGB; p.dstA = m.Groups[4].Success ? Value(m.Groups[4].Value, s_Blend) : p.dstRGB;
            }
        }

        // ---------- перевод ----------
        private const string Prelude = @"
#define float2 vec2
#define float3 vec3
#define float4 vec4
#define half float
#define half2 vec2
#define half3 vec3
#define half4 vec4
#define fixed float
#define fixed2 vec2
#define fixed3 vec3
#define fixed4 vec4
#define float4x4 mat4
#define float3x3 mat3
#define half3x3 mat3
#define lerp mix
#define frac fract
#define saturate(x) clamp(x, 0.0, 1.0)
#define mul(a, b) ((a) * (b))
#define tex2D(s, u) texture(s, (u).xy)
#define tex2Dlod(s, u) textureLod(s, (u).xy, (u).w)
#define tex2Dbias(s, u) texture(s, (u).xy, (u).w)
#define ddx dFdx
#define ddy dFdy
#define fmod(a, b) ((a) - (b) * trunc((a) / (b)))
#define atan2(y, x) atan(y, x)
#define rsqrt inversesqrt
#define UNITY_VERTEX_INPUT_INSTANCE_ID
#define UNITY_VERTEX_OUTPUT_STEREO
#define UNITY_SETUP_INSTANCE_ID(v)
#define UNITY_TRANSFER_INSTANCE_ID(a, b)
#define UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o)
#define UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(o)
#define UNITY_INITIALIZE_OUTPUT(t, o)
#define UNITY_LOOP [loop]
#define UNITY_MATRIX_VP unity_MatrixVP
#define UNITY_MATRIX_V unity_MatrixV
uniform mat4 unity_ObjectToWorld;
uniform mat4 unity_WorldToObject;
uniform mat4 unity_MatrixVP;
uniform mat4 unity_MatrixV;
uniform vec4 _Time;
uniform vec4 _ScreenParams;
uniform vec3 _WorldSpaceCameraPos;
vec4 UnityWorldToClipPos(vec3 p) { return unity_MatrixVP * vec4(p, 1.0); }
vec4 UnityObjectToClipPos(vec4 p) { return unity_MatrixVP * (unity_ObjectToWorld * vec4(p.xyz, 1.0)); }
vec4 UnityObjectToClipPos(vec3 p) { return unity_MatrixVP * (unity_ObjectToWorld * vec4(p, 1.0)); }
vec3 UnityObjectToWorldNormal(vec3 n) { return normalize(mat3(unity_ObjectToWorld) * n); }
vec3 UnityObjectToWorldDir(vec3 n) { return normalize(mat3(unity_ObjectToWorld) * n); }
float UnityGet2DClipping(vec2 p, vec4 r) { vec2 i = step(r.xy, p) * step(p, r.zw); return i.x * i.y; }
";
        private sealed class Func { public string name, text; public int at; }

        internal static GpuProgram Compile(Shader shader, ShaderPass pass, List<string> keywords, bool skinned)
        {
            string cg = pass.cg; for (int depth = 0; depth < 4 && cg.Contains("#include"); depth++) cg = Regex.Replace(cg, "#include\\s+\"([^\"]+)\"", mm => Include(mm.Groups[1].Value));
            cg = Regex.Replace(cg, @"TRANSFORM_TEX\s*\(([^,()]+),\s*(\w+)\)", "(($1).xy * $2_ST.xy + $2_ST.zw)");
            cg = StripComments(cg); cg = Regex.Replace(cg, @"#pragma[^\n]*", "");
            cg = Preprocess(cg, keywords);
            cg = Regex.Replace(cg, @"\bclip\s*\(([^;]*)\)\s*;", "if (($1) < 0.0) discard;");
            cg = Regex.Replace(cg, @"\[(?:unroll|loop|branch|flatten)[^\]]*\]", "");
            // структуры
            var structs = new Dictionary<string, List<(string type, string name, string sem)>>(); var structText = new StringBuilder();
            cg = Regex.Replace(cg, @"\bstruct\s+(\w+)\s*\{([^}]*)\}\s*;", mm =>
            {
                var l = new List<(string, string, string)>(); var b = new StringBuilder("struct " + mm.Groups[1].Value + " {\n");
                foreach (Match f in Regex.Matches(mm.Groups[2].Value, @"(?:nointerpolation\s+|centroid\s+)?(\w+)\s+(\w+)\s*:\s*(\w+)\s*;")) { l.Add((f.Groups[1].Value, f.Groups[2].Value, f.Groups[3].Value.ToUpperInvariant())); b.Append(f.Groups[1].Value + " " + f.Groups[2].Value + ";\n"); }
                structs[mm.Groups[1].Value] = l; structText.Append(b.Append("};\n")); return "\n";
            });
            // функции верхнего уровня
            var funcs = new List<Func>(); var rest = new StringBuilder(); int pos = 0;
            foreach (Match f in Regex.Matches(cg, @"\b(?:inline\s+)?(\w+)\s+(\w+)\s*\(([^()]*)\)\s*(?::\s*\w+\s*)?\{"))
            {
                if (f.Index < pos || f.Groups[1].Value == "struct" || f.Groups[1].Value == "else" || f.Groups[1].Value == "return") continue;
                string bodyText = Block(cg, f.Index + f.Length - 1, out int end); rest.Append(cg, pos, f.Index - pos);
                string args = Regex.Replace(f.Groups[3].Value, @"\s*:\s*\w+", "");
                funcs.Add(new Func { name = f.Groups[2].Value, text = f.Groups[1].Value + " " + f.Groups[2].Value + "(" + args + ")\n{" + bodyText + "}\n", at = rest.Length }); pos = end;
            }
            rest.Append(cg, pos, cg.Length - pos);
            string globals = rest.ToString();
            var uniforms = new List<GpuUniform>();
            globals = Regex.Replace(globals, @"(?m)^\s*(?:uniform\s+)?(sampler2D|float4x4|float4|float3|float2|float|half4|half3|half2|half|fixed4|fixed3|fixed2|fixed|int)\s+(\w+)\s*(?:\[\s*(\d+)\s*\])?\s*;", mm =>
            {
                string t = mm.Groups[1].Value; int n = mm.Groups[3].Success ? int.Parse(mm.Groups[3].Value) : 1;
                uniforms.Add(new GpuUniform { name = mm.Groups[2].Value, type = t == "sampler2D" ? 't' : t == "float4x4" ? 'm' : t == "int" ? 'i' : t.EndsWith("4") ? '4' : t.EndsWith("3") ? '3' : t.EndsWith("2") ? '2' : '1', count = n });
                return "uniform " + (t == "sampler2D" ? "highp sampler2D" : t) + " " + mm.Groups[2].Value + (mm.Groups[3].Success ? "[" + n + "]" : "") + ";\n";
            });
            foreach (string b in new[] { "unity_ObjectToWorld", "unity_WorldToObject", "unity_MatrixVP", "unity_MatrixV" }) uniforms.Add(new GpuUniform { name = b, type = 'm', count = 1 });
            uniforms.Add(new GpuUniform { name = "_Time", type = '4', count = 1 }); uniforms.Add(new GpuUniform { name = "_ScreenParams", type = '4', count = 1 }); uniforms.Add(new GpuUniform { name = "_WorldSpaceCameraPos", type = '3', count = 1 });
            uniforms.Add(new GpuUniform { name = "mm_CanvasColor", type = '4', count = 1 }); if (skinned) uniforms.Add(new GpuUniform { name = "mm_Bones", type = 'm', count = 32 });

            string defs = string.Concat(keywords.Select(k => "#define " + k + " 1\n"));
            string header = "#version 300 es\nprecision highp float;\nprecision highp int;\n" + defs + Prelude + structText;
            Func vf = funcs.First(f => f.name == pass.vertex), ff = funcs.First(f => f.name == pass.fragment);
            string appdata = Regex.Match(vf.text, @"\(\s*(\w+)\s+(\w+)").Groups[1].Value, v2f = Regex.Match(vf.text, @"^(\w+)").Groups[1].Value;
            var vs = new StringBuilder(header); var main = new StringBuilder("void main() {\n  " + appdata + " v;\n");
            vs.Append("layout(location=0) in vec3 a_pos;\nlayout(location=1) in vec3 a_nrm;\nlayout(location=2) in vec4 a_col;\nlayout(location=3) in vec4 a_uv0;\nlayout(location=4) in vec4 a_uv1;\nlayout(location=5) in vec4 a_uv2;\nlayout(location=6) in float a_bone;\nuniform vec4 mm_CanvasColor;\n");
            if (skinned) vs.Append("uniform mat4 mm_Bones[32];\n");
            main.Append(skinned ? "  mat4 mm_m = mm_Bones[int(a_bone + 0.5)]; vec4 mm_p = vec4((mm_m * vec4(a_pos, 1.0)).xyz, 1.0); vec3 mm_n = normalize(mat3(mm_m) * a_nrm);\n" : "  vec4 mm_p = vec4(a_pos, 1.0); vec3 mm_n = a_nrm;\n");
            foreach (var (type, name, sem) in structs[appdata])
            {
                string src = sem switch { "POSITION" => "mm_p", "NORMAL" => "vec4(mm_n, 0.0)", "TANGENT" => "vec4(1.0, 0.0, 0.0, 1.0)", "COLOR" => "(a_col * mm_CanvasColor)", "TEXCOORD0" => "a_uv0", "TEXCOORD1" => "a_uv1", "TEXCOORD2" => "a_uv2", _ => "vec4(0.0)" };
                string cut = type.EndsWith("4") ? "" : type.EndsWith("3") ? ".xyz" : type.EndsWith("2") ? ".xy" : ".x"; main.Append("  v." + name + " = (" + src + ")" + cut + ";\n");
            }
            main.Append("  " + v2f + " o = " + pass.vertex + "(v);\n");
            var fs = new StringBuilder(header); var fmain = new StringBuilder("out vec4 mm_out;\nvoid main() {\n  " + v2f + " i;\n");
            foreach (var (type, name, sem) in structs[v2f])
            {
                if (sem == "SV_POSITION" || sem == "POSITION") { main.Append("  gl_Position = o." + name + ";\n"); fmain.Append("  i." + name + " = gl_FragCoord;\n"); continue; }
                vs.Append("out " + type + " v_" + name + ";\n"); fs.Append("in " + type + " v_" + name + ";\n"); main.Append("  v_" + name + " = o." + name + ";\n"); fmain.Append("  i." + name + " = v_" + name + ";\n");
            }
            main.Append("}\n"); fmain.Append("  mm_out = " + pass.fragment + "(i);\n}\n");
            string vsrc = vs + "\n" + globals + "\n" + Reach(funcs, pass.vertex) + main, fsrc = fs + "\n" + globals + "\n" + Reach(funcs, pass.fragment) + fmain;
            var program = new GpuProgram { skinned = skinned, uniforms = uniforms.Where(u => Regex.IsMatch(vsrc + fsrc, @"\b" + u.name + @"\b")).ToArray() };
            for (int i = 0; i < program.uniforms.Length; i++)
            {
                GpuUniform u = program.uniforms[i]; u.index = i; u.id = Shader.PropertyToID(u.name);
                if (u.name == "unity_ObjectToWorld") program.objectToWorld = u; else if (u.name == "mm_Bones") program.bones = u; else if (u.name == "mm_CanvasColor") program.canvasColor = u;
            }
            program.handle = PreviewEngine.Host.Gfx.CreateProgram(shader.name, vsrc, fsrc, program.uniforms.Select(u => u.name).ToArray());
            return program;
        }

        private static string Reach(List<Func> all, string entry)
        {
            var need = new HashSet<string> { entry }; bool grow = true;
            while (grow) { grow = false; foreach (Func f in all) if (need.Contains(f.name)) foreach (Func g in all) if (!need.Contains(g.name) && Regex.IsMatch(f.text, @"\b" + g.name + @"\s*\(")) { need.Add(g.name); grow = true; } }
            return string.Concat(all.Where(f => need.Contains(f.name)).Select(f => f.text));
        }
        private static string Include(string file)
        {
            foreach (var kv in PreviewEngine.Host.Resources) if (kv.Key.EndsWith("/" + file, StringComparison.Ordinal)) return "\n" + StripComments(Encoding.UTF8.GetString(kv.Value).TrimStart('\uFEFF')) + "\n";
            return "\n";
        }
        /// <summary>Простая обработка #if defined / #ifdef / #ifndef / #else / #endif по набору ключевых слов.</summary>
        private static string Preprocess(string s, List<string> on)
        {
            var o = new StringBuilder(); var stack = new Stack<(bool active, bool parent)>(); bool active = true; var defined = new HashSet<string>(on);
            foreach (string line in s.Split('\n'))
            {
                string t = line.Trim(); Match m;
                if ((m = Regex.Match(t, @"^#\s*(ifdef|ifndef)\s+(\w+)")).Success) { bool c = defined.Contains(m.Groups[2].Value) == (m.Groups[1].Value == "ifdef"); stack.Push((c, active)); active = active && c; continue; }
                if ((m = Regex.Match(t, @"^#\s*if\s+(.*)$")).Success) { string e = m.Groups[1].Value; bool c = e.Split(new[] { "||" }, StringSplitOptions.None).Any(p => p.Split(new[] { "&&" }, StringSplitOptions.None).All(x => { x = x.Trim(); bool neg = x.StartsWith("!"); x = Regex.Replace(x, @"[!()\s]|defined", ""); return (defined.Contains(x) || x == "1") != neg; })); stack.Push((c, active)); active = active && c; continue; }
                if (Regex.IsMatch(t, @"^#\s*else")) { var (c, p) = stack.Pop(); stack.Push((!c, p)); active = p && !c; continue; }
                if (Regex.IsMatch(t, @"^#\s*endif")) { active = stack.Pop().parent; continue; }
                if (!active) continue; if ((m = Regex.Match(t, @"^#\s*define\s+(\w+)\s*$")).Success) defined.Add(m.Groups[1].Value);
                o.Append(line).Append('\n');
            }
            return o.ToString();
        }
    }
}
