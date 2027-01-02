// OpenGL ES 3 без окна (EGL surfaceless): рисует кадры игры в память.
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Runtime.InteropServices;
using System.Text;
using UnityEngine;

namespace MonsterMart.Preview
{
    internal sealed unsafe class GlesGfx : IGfx
    {
        private const string E = "libEGL.so.1", G = "libGLESv2.so.2";
        [DllImport(E)] private static extern IntPtr eglGetPlatformDisplay(int p, IntPtr n, IntPtr a);
        [DllImport(E)] private static extern int eglInitialize(IntPtr d, out int a, out int b);
        [DllImport(E)] private static extern int eglChooseConfig(IntPtr d, int[] a, IntPtr[] c, int n, out int o);
        [DllImport(E)] private static extern int eglBindAPI(int a);
        [DllImport(E)] private static extern IntPtr eglCreateContext(IntPtr d, IntPtr c, IntPtr s, int[] a);
        [DllImport(E)] private static extern int eglMakeCurrent(IntPtr d, IntPtr a, IntPtr b, IntPtr c);
        [DllImport(G)] private static extern uint glCreateShader(int t);
        [DllImport(G)] private static extern void glShaderSource(uint s, int n, byte** src, int* len);
        [DllImport(G)] private static extern void glCompileShader(uint s);
        [DllImport(G)] private static extern void glGetShaderiv(uint s, int p, out int v);
        [DllImport(G)] private static extern void glGetShaderInfoLog(uint s, int n, out int l, byte[] b);
        [DllImport(G)] private static extern uint glCreateProgram();
        [DllImport(G)] private static extern void glAttachShader(uint p, uint s);
        [DllImport(G)] private static extern void glLinkProgram(uint p);
        [DllImport(G)] private static extern void glGetProgramiv(uint s, int p, out int v);
        [DllImport(G)] private static extern void glGetProgramInfoLog(uint s, int n, out int l, byte[] b);
        [DllImport(G)] private static extern void glUseProgram(uint p);
        [DllImport(G)] private static extern int glGetUniformLocation(uint p, byte[] n);
        [DllImport(G)] private static extern void glUniform1i(int l, int v);
        [DllImport(G)] private static extern void glUniform1f(int l, float a);
        [DllImport(G)] private static extern void glUniform2f(int l, float a, float b);
        [DllImport(G)] private static extern void glUniform3f(int l, float a, float b, float c);
        [DllImport(G)] private static extern void glUniform4fv(int l, int n, float* v);
        [DllImport(G)] private static extern void glUniformMatrix4fv(int l, int n, byte t, float* v);
        [DllImport(G)] private static extern void glGenTextures(int n, out uint t);
        [DllImport(G)] private static extern void glBindTexture(int t, uint x);
        [DllImport(G)] private static extern void glActiveTexture(int t);
        [DllImport(G)] private static extern void glTexImage2D(int t, int l, int i, int w, int h, int b, int f, int ty, byte* d);
        [DllImport(G)] private static extern void glTexParameteri(int t, int p, int v);
        [DllImport(G)] private static extern void glGenerateMipmap(int t);
        [DllImport(G)] private static extern void glPixelStorei(int p, int v);
        [DllImport(G)] private static extern void glDeleteTextures(int n, ref uint t);
        [DllImport(G)] private static extern void glGenBuffers(int n, out uint b);
        [DllImport(G)] private static extern void glDeleteBuffers(int n, ref uint b);
        [DllImport(G)] private static extern void glBindBuffer(int t, uint b);
        [DllImport(G)] private static extern void glBufferData(int t, nint s, void* d, int u);
        [DllImport(G)] private static extern void glGenVertexArrays(int n, out uint a);
        [DllImport(G)] private static extern void glDeleteVertexArrays(int n, ref uint a);
        [DllImport(G)] private static extern void glBindVertexArray(uint a);
        [DllImport(G)] private static extern void glEnableVertexAttribArray(int i);
        [DllImport(G)] private static extern void glVertexAttribPointer(int i, int s, int t, byte n, int st, nint o);
        [DllImport(G)] private static extern void glDrawElements(int m, int n, int t, nint o);
        [DllImport(G)] private static extern void glViewport(int x, int y, int w, int h);
        [DllImport(G)] private static extern void glClearColor(float r, float g, float b, float a);
        [DllImport(G)] private static extern void glClear(int m);
        [DllImport(G)] private static extern void glEnable(int c);
        [DllImport(G)] private static extern void glDisable(int c);
        [DllImport(G)] private static extern void glBlendFuncSeparate(int a, int b, int c, int d);
        [DllImport(G)] private static extern void glDepthMask(byte b);
        [DllImport(G)] private static extern void glDepthFunc(int f);
        [DllImport(G)] private static extern void glCullFace(int f);
        [DllImport(G)] private static extern void glFrontFace(int f);
        [DllImport(G)] private static extern void glColorMask(byte r, byte g, byte b, byte a);
        [DllImport(G)] private static extern void glGenFramebuffers(int n, out uint f);
        [DllImport(G)] private static extern void glDeleteFramebuffers(int n, ref uint f);
        [DllImport(G)] private static extern void glBindFramebuffer(int t, uint f);
        [DllImport(G)] private static extern void glGenRenderbuffers(int n, out uint r);
        [DllImport(G)] private static extern void glDeleteRenderbuffers(int n, ref uint r);
        [DllImport(G)] private static extern void glBindRenderbuffer(int t, uint r);
        [DllImport(G)] private static extern void glRenderbufferStorageMultisample(int t, int s, int f, int w, int h);
        [DllImport(G)] private static extern void glFramebufferRenderbuffer(int t, int a, int rt, uint r);
        [DllImport(G)] private static extern void glFramebufferTexture2D(int t, int a, int tt, uint x, int l);
        [DllImport(G)] private static extern int glCheckFramebufferStatus(int t);
        [DllImport(G)] private static extern void glBlitFramebuffer(int a, int b, int c, int d, int e, int f, int g, int h, int m, int fl);
        [DllImport(G)] private static extern void glReadPixels(int x, int y, int w, int h, int f, int t, byte* d);
        [DllImport(G)] private static extern int glGetError();

        private sealed class Prog { public uint id; public int[] loc; }
        private sealed class MeshRes { public uint vao, vbo, ibo; }
        private sealed class Target { public uint fbo, color, depth, resolve; public int w, h, texture; }
        private readonly List<Prog> m_Programs = new List<Prog>();
        private readonly Dictionary<int, uint> m_Tex = new Dictionary<int, uint>();
        private readonly Dictionary<int, (int w, int h)> m_TexSize = new Dictionary<int, (int, int)>();
        private readonly Dictionary<int, MeshRes> m_Mesh = new Dictionary<int, MeshRes>();
        private readonly Dictionary<int, Target> m_Target = new Dictionary<int, Target>();
        private int m_Next = 1; private readonly Target m_Main; private Prog m_Cur;
        private const int FB = 0x8D40, READ = 0x8CA8, DRAW = 0x8CA9, RB = 0x8D41, T2D = 0x0DE1;

        public GlesGfx(int w, int h)
        {
            IntPtr d = eglGetPlatformDisplay(0x31DD, IntPtr.Zero, IntPtr.Zero); eglInitialize(d, out _, out _); eglBindAPI(0x30A0); var cfg = new IntPtr[1];
            eglChooseConfig(d, new[] { 0x3040, 0x40, 0x3038 }, cfg, 1, out _); IntPtr c = eglCreateContext(d, cfg[0], IntPtr.Zero, new[] { 0x3098, 3, 0x3038 });
            if (eglMakeCurrent(d, IntPtr.Zero, IntPtr.Zero, c) == 0) throw new Exception("EGL: не удалось создать контекст");
            glFrontFace(0x0900); glPixelStorei(0x0CF5, 1); m_Main = MakeTarget(w, h, 0); glBindFramebuffer(FB, m_Main.fbo);
        }
        private Target MakeTarget(int w, int h, uint texture)
        {
            var t = new Target { w = w, h = h }; glGenFramebuffers(1, out t.fbo); glBindFramebuffer(FB, t.fbo);
            glGenRenderbuffers(1, out t.color); glBindRenderbuffer(RB, t.color); glRenderbufferStorageMultisample(RB, 4, 0x8058, w, h); glFramebufferRenderbuffer(FB, 0x8CE0, RB, t.color);
            glGenRenderbuffers(1, out t.depth); glBindRenderbuffer(RB, t.depth); glRenderbufferStorageMultisample(RB, 4, 0x88F0, w, h); glFramebufferRenderbuffer(FB, 0x821A, RB, t.depth);
            if (glCheckFramebufferStatus(FB) != 0x8CD5) throw new Exception("Неполный кадровый буфер");
            glGenFramebuffers(1, out t.resolve); glBindFramebuffer(FB, t.resolve);
            if (texture != 0) glFramebufferTexture2D(FB, 0x8CE0, T2D, texture, 0);
            else { glGenRenderbuffers(1, out uint r); glBindRenderbuffer(RB, r); glRenderbufferStorageMultisample(RB, 0, 0x8058, w, h); glFramebufferRenderbuffer(FB, 0x8CE0, RB, r); }
            return t;
        }
        private static uint Compile(int type, string src, string name)
        {
            uint s = glCreateShader(type); byte[] b = Encoding.UTF8.GetBytes(src); fixed (byte* p = b) { byte* q = p; int n = b.Length; glShaderSource(s, 1, &q, &n); }
            glCompileShader(s); glGetShaderiv(s, 0x8B81, out int ok);
            if (ok == 0) { var log = new byte[8192]; glGetShaderInfoLog(s, log.Length, out int l, log); File.WriteAllText("/tmp/shader-error.glsl", src); throw new Exception("Шейдер " + name + ":\n" + Encoding.UTF8.GetString(log, 0, l) + "\n(текст: /tmp/shader-error.glsl)"); }
            return s;
        }
        public int CreateProgram(string name, string vertex, string fragment, string[] uniforms)
        {
            var p = new Prog { id = glCreateProgram() }; glAttachShader(p.id, Compile(0x8B31, vertex, name)); glAttachShader(p.id, Compile(0x8B30, fragment, name)); glLinkProgram(p.id); glGetProgramiv(p.id, 0x8B82, out int ok);
            if (ok == 0) { var log = new byte[8192]; glGetProgramInfoLog(p.id, log.Length, out int l, log); throw new Exception("Сборка шейдера " + name + ": " + Encoding.UTF8.GetString(log, 0, l)); }
            p.loc = new int[uniforms.Length]; for (int i = 0; i < uniforms.Length; i++) p.loc[i] = glGetUniformLocation(p.id, Encoding.ASCII.GetBytes(uniforms[i] + "\0")); m_Programs.Add(p); return m_Programs.Count - 1;
        }
        public int CreateTexture() { glGenTextures(1, out uint t); m_Tex[m_Next] = t; return m_Next++; }
        public void UploadTexture(int id, int w, int h, int ch, byte[] data, int flags)
        {
            glActiveTexture(0x84C0); glBindTexture(T2D, m_Tex[id]); fixed (byte* p = data) glTexImage2D(T2D, 0, ch == 1 ? 0x8229 : 0x8058, w, h, 0, ch == 1 ? 0x1903 : 0x1908, 0x1401, p);
            if (ch == 1) { glTexParameteri(T2D, 0x8E42, 1); glTexParameteri(T2D, 0x8E43, 1); glTexParameteri(T2D, 0x8E44, 1); glTexParameteri(T2D, 0x8E45, 0x1903); }
            Params(flags); if ((flags & 4) != 0) glGenerateMipmap(T2D); m_TexSize[id] = (w, h);
        }
        private static void Params(int flags)
        {
            bool lin = (flags & 1) != 0, mip = (flags & 4) != 0; glTexParameteri(T2D, 0x2801, mip ? 0x2703 : lin ? 0x2601 : 0x2600); glTexParameteri(T2D, 0x2800, lin ? 0x2601 : 0x2600); int wrap = (flags & 2) != 0 ? 0x2901 : 0x812F; glTexParameteri(T2D, 0x2802, wrap); glTexParameteri(T2D, 0x2803, wrap);
        }
        public void DeleteTexture(int id) { if (m_Tex.Remove(id, out uint t)) glDeleteTextures(1, ref t); }
        public int CreateMesh()
        {
            var m = new MeshRes(); glGenVertexArrays(1, out m.vao); glGenBuffers(1, out m.vbo); glGenBuffers(1, out m.ibo); glBindVertexArray(m.vao); glBindBuffer(0x8892, m.vbo); glBindBuffer(0x8893, m.ibo);
            int[] size = { 3, 3, 4, 4, 4, 4, 1 }; int off = 0; for (int i = 0; i < 7; i++) { glEnableVertexAttribArray(i); glVertexAttribPointer(i, size[i], 0x1406, 0, GfxCommand.VertexFloats * 4, off); off += size[i] * 4; }
            m_Mesh[m_Next] = m; return m_Next++;
        }
        public void UploadMesh(int id, float[] v, int n, int[] idx, int ni, bool dyn) { MeshRes m = m_Mesh[id]; glBindVertexArray(m.vao); glBindBuffer(0x8892, m.vbo); fixed (float* p = v) glBufferData(0x8892, n * 4, p, dyn ? 0x88E8 : 0x88E4); fixed (int* p = idx) glBufferData(0x8893, ni * 4, p, dyn ? 0x88E8 : 0x88E4); }
        public void DeleteMesh(int id) { if (!m_Mesh.Remove(id, out MeshRes m)) return; glDeleteBuffers(1, ref m.vbo); glDeleteBuffers(1, ref m.ibo); glDeleteVertexArrays(1, ref m.vao); }
        public int CreateTarget(int w, int h, int texture)
        {
            glBindTexture(T2D, m_Tex[texture]); glTexImage2D(T2D, 0, 0x8058, w, h, 0, 0x1908, 0x1401, null); Params(1 | 4); glGenerateMipmap(T2D); Target t = MakeTarget(w, h, m_Tex[texture]); t.texture = texture; m_Target[m_Next] = t; glBindFramebuffer(FB, m_Main.fbo); return m_Next++;
        }
        public void DeleteTarget(int id) { if (!m_Target.Remove(id, out Target t)) return; glDeleteFramebuffers(1, ref t.fbo); glDeleteFramebuffers(1, ref t.resolve); glDeleteRenderbuffers(1, ref t.color); glDeleteRenderbuffers(1, ref t.depth); }

        private static readonly int[] s_Blend = { 0, 1, 0x0306, 0x0300, 0x0307, 0x0302, 0x0301, 0x0304, 0x0305, 0x0308, 0x0303 };
        private static readonly int[] s_Test = { 0x0207, 0x0200, 0x0201, 0x0202, 0x0203, 0x0204, 0x0205, 0x0206, 0x0207 };
        public void Submit(int[] c, int n, float[] data, int nd)
        {
            fixed (float* f = data)
            {
                int k = 0;
                for (int i = 0; i < n;)
                    switch (c[i++])
                    {
                        case GfxCommand.Target: glBindFramebuffer(FB, m_Target[c[i++]].fbo); break;
                        case GfxCommand.EndTarget: { Target t = m_Target[c[i++]]; Resolve(t); glBindTexture(T2D, m_Tex[t.texture]); glGenerateMipmap(T2D); glBindFramebuffer(FB, m_Main.fbo); break; }
                        case GfxCommand.Viewport: glViewport(c[i], c[i + 1], c[i + 2], c[i + 3]); i += 4; break;
                        case GfxCommand.Clear: { int m = c[i++]; glColorMask(1, 1, 1, 1); glDepthMask(1); glClearColor(f[k], f[k + 1], f[k + 2], f[k + 3]); k += 4; glClear(((m & 1) != 0 ? 0x4000 : 0) | ((m & 2) != 0 ? 0x100 : 0)); break; }
                        case GfxCommand.State:
                            if (c[i] != 0) { glEnable(0x0BE2); glBlendFuncSeparate(s_Blend[c[i + 1]], s_Blend[c[i + 2]], s_Blend[c[i + 3]], s_Blend[c[i + 4]]); } else glDisable(0x0BE2);
                            if (c[i + 5] == 0 && (c[i + 6] == 8 || c[i + 6] == 0)) glDisable(0x0B71); else { glEnable(0x0B71); glDepthFunc(s_Test[c[i + 6]]); }
                            glDepthMask((byte)c[i + 5]); if (c[i + 7] == 0) glDisable(0x0B44); else { glEnable(0x0B44); glCullFace(c[i + 7] == 1 ? 0x0404 : 0x0405); }
                            { int m = c[i + 8]; glColorMask((byte)(m >> 3 & 1), (byte)(m >> 2 & 1), (byte)(m >> 1 & 1), (byte)(m & 1)); } i += 9; break;
                        case GfxCommand.Program: m_Cur = m_Programs[c[i++]]; glUseProgram(m_Cur.id); break;
                        case GfxCommand.Uniform1: glUniform1f(m_Cur.loc[c[i++]], f[k]); k++; break;
                        case GfxCommand.Uniform2: glUniform2f(m_Cur.loc[c[i++]], f[k], f[k + 1]); k += 2; break;
                        case GfxCommand.Uniform3: glUniform3f(m_Cur.loc[c[i++]], f[k], f[k + 1], f[k + 2]); k += 3; break;
                        case GfxCommand.Uniform4: glUniform4fv(m_Cur.loc[c[i]], c[i + 1], f + k); k += 4 * c[i + 1]; i += 2; break;
                        case GfxCommand.Matrix: glUniformMatrix4fv(m_Cur.loc[c[i]], c[i + 1], 0, f + k); k += 16 * c[i + 1]; i += 2; break;
                        case GfxCommand.Texture: glActiveTexture(0x84C0 + c[i]); glBindTexture(T2D, m_Tex[c[i + 2]]); glUniform1i(m_Cur.loc[c[i + 1]], c[i]); i += 3; break;
                        case GfxCommand.Draw: glBindVertexArray(m_Mesh[c[i]].vao); glDrawElements(4, c[i + 2], 0x1405, c[i + 1] * 4); i += 3; break;
                        default: throw new Exception("Неизвестная команда");
                    }
            }
            int e = glGetError(); if (e != 0) Console.WriteLine("GL error 0x" + e.ToString("x"));
        }
        private static void Resolve(Target t) { glBindFramebuffer(READ, t.fbo); glBindFramebuffer(DRAW, t.resolve); glBlitFramebuffer(0, 0, t.w, t.h, 0, 0, t.w, t.h, 0x4000, 0x2600); }

        /// <summary>Готовый кадр целиком, строки снизу вверх.</summary>
        public byte[] ReadMain() { Resolve(m_Main); glBindFramebuffer(FB, m_Main.resolve); byte[] px = Read(m_Main.w, m_Main.h); glBindFramebuffer(FB, m_Main.fbo); return px; }
        public void SaveMain(string path, int divide = 1, int skip = 0)
        {
            byte[] px = ReadMain();
            if (skip > 0) px = px.AsSpan(skip * m_Main.w * 4).ToArray(); // без нижней полосы с кнопками
            Png.Save(path, px, m_Main.w, m_Main.h - skip, false, divide);
        }
        public void SaveTarget(string path, int target) { Target t = m_Target[target]; glBindFramebuffer(FB, t.resolve); byte[] px = Read(t.w, t.h); glBindFramebuffer(FB, m_Main.fbo); Png.Save(path, px, t.w, t.h, true, 1); }
        private static byte[] Read(int w, int h) { var px = new byte[w * h * 4]; fixed (byte* p = px) glReadPixels(0, 0, w, h, 0x1908, 0x1401, p); return px; }
    }

    internal static class Png
    {
        public static void Save(string path, byte[] rgba, int w, int h, bool alpha, int divide)
        {
            if (divide > 1) { rgba = Shrink(rgba, ref w, ref h, divide); }
            int bpp = alpha ? 4 : 3; var raw = new byte[h * (w * bpp + 1)]; int k = 0;
            for (int y = h - 1; y >= 0; y--) { raw[k++] = 0; for (int x = 0; x < w; x++) { int i = (y * w + x) * 4; raw[k++] = rgba[i]; raw[k++] = rgba[i + 1]; raw[k++] = rgba[i + 2]; if (alpha) raw[k++] = rgba[i + 3]; } }
            using var ms = new MemoryStream(); using (var z = new ZLibStream(ms, CompressionLevel.Fastest, true)) z.Write(raw);
            using FileStream f = File.Create(path); f.Write(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }); var hd = new byte[13]; Be(hd, 0, w); Be(hd, 4, h); hd[8] = 8; hd[9] = (byte)(alpha ? 6 : 2);
            Chunk(f, "IHDR", hd); Chunk(f, "IDAT", ms.ToArray()); Chunk(f, "IEND", new byte[0]);
        }
        private static byte[] Shrink(byte[] s, ref int w, ref int h, int d) { int nw = w / d, nh = h / d; var r = new byte[nw * nh * 4]; for (int y = 0; y < nh; y++) for (int x = 0; x < nw; x++) for (int c = 0; c < 4; c++) { int a = 0; for (int j = 0; j < d; j++) for (int i = 0; i < d; i++) a += s[((y * d + j) * w + x * d + i) * 4 + c]; r[(y * nw + x) * 4 + c] = (byte)(a / (d * d)); } w = nw; h = nh; return r; }
        private static void Be(byte[] b, int o, int v) { b[o] = (byte)(v >> 24); b[o + 1] = (byte)(v >> 16); b[o + 2] = (byte)(v >> 8); b[o + 3] = (byte)v; }
        private static void Chunk(Stream f, string type, byte[] d) { var b = new byte[4]; Be(b, 0, d.Length); f.Write(b); byte[] t = Encoding.ASCII.GetBytes(type); f.Write(t); f.Write(d); uint c = Crc(t, 0xffffffff); c = Crc(d, c) ^ 0xffffffff; Be(b, 0, (int)c); f.Write(b); }
        private static uint Crc(byte[] d, uint c) { foreach (byte x in d) { c ^= x; for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? 0xedb88320 ^ (c >> 1) : c >> 1; } return c; }
    }
}
