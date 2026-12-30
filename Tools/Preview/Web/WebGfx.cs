// WebGL2: команды кадра разбирает main.js, здесь только передача указателей без копирования.
using System.Runtime.InteropServices.JavaScript;
using System.Runtime.Versioning;
using UnityEngine;

namespace MonsterMart.Preview
{
    [SupportedOSPlatform("browser")]
    internal sealed unsafe partial class WebGfx : IGfx
    {
        [JSImport("gfx.program", "mm")] private static partial int JsProgram(string name, string vertex, string fragment, [JSMarshalAs<JSType.Array<JSType.String>>] string[] uniforms);
        [JSImport("gfx.createTexture", "mm")] private static partial int JsCreateTexture();
        [JSImport("gfx.uploadTexture", "mm")] private static partial void JsUploadTexture(int id, int width, int height, int channels, nint data, int flags);
        [JSImport("gfx.deleteTexture", "mm")] private static partial void JsDeleteTexture(int id);
        [JSImport("gfx.createMesh", "mm")] private static partial int JsCreateMesh();
        [JSImport("gfx.uploadMesh", "mm")] private static partial void JsUploadMesh(int id, nint vertices, int floats, nint indices, int count, bool dynamic);
        [JSImport("gfx.deleteMesh", "mm")] private static partial void JsDeleteMesh(int id);
        [JSImport("gfx.createTarget", "mm")] private static partial int JsCreateTarget(int width, int height, int texture);
        [JSImport("gfx.deleteTarget", "mm")] private static partial void JsDeleteTarget(int id);
        [JSImport("gfx.submit", "mm")] private static partial void JsSubmit(nint commands, int commandCount, nint data);

        public int CreateProgram(string name, string vertex, string fragment, string[] uniforms) => JsProgram(name, vertex, fragment, uniforms);
        public int CreateTexture() => JsCreateTexture();
        public void UploadTexture(int texture, int width, int height, int channels, byte[] data, int flags) { fixed (byte* p = data) JsUploadTexture(texture, width, height, channels, (nint)p, flags); }
        public void DeleteTexture(int texture) => JsDeleteTexture(texture);
        public int CreateMesh() => JsCreateMesh();
        public void UploadMesh(int mesh, float[] vertices, int floatCount, int[] indices, int indexCount, bool dynamic) { fixed (float* v = vertices) fixed (int* i = indices) JsUploadMesh(mesh, (nint)v, floatCount, (nint)i, indexCount, dynamic); }
        public void DeleteMesh(int mesh) => JsDeleteMesh(mesh);
        public int CreateTarget(int width, int height, int texture) => JsCreateTarget(width, height, texture);
        public void DeleteTarget(int target) => JsDeleteTarget(target);
        public void Submit(int[] commands, int commandCount, float[] data, int dataCount) { fixed (int* c = commands) fixed (float* d = data) JsSubmit((nint)c, commandCount, (nint)d); }
    }
}
