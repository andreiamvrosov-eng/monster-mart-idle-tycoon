using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace MonsterMart.Game
{
    public enum MeshKind { Lit = 0, Glow = 1, Screen = 2 }

    /// <summary>
    /// Модель, запечённая скриптами из Tools/Art: сетка, кости, точки крепления.
    /// Каждая вершина жёстко привязана к одной кости, поэтому анимация дешёвая.
    /// </summary>
    public sealed class ModelAsset
    {
        public struct Bone { public string name; public int parent; public Vector3 position; }
        public struct Socket { public string name; public int bone; public Vector3 position; }

        public sealed class Part
        {
            public MeshKind kind;
            public Vector3[] vertices;
            public Vector3[] normals;
            public Color32[] colors;
            /// <summary>xy — развёртка, z — глянец, w — свечение (0..1 = 0..4).</summary>
            public Vector4[] uv;
            public byte[] bones;
            public int[] triangles;
            public Bounds bounds;
            private Mesh _mesh;

            public Mesh GetMesh(ModelAsset owner)
            {
                if (_mesh == null) _mesh = Build(owner);
                return _mesh;
            }

            private Mesh Build(ModelAsset owner)
            {
                var mesh = new Mesh { name = owner.Name + "_" + kind };
                mesh.SetVertices(vertices);
                mesh.SetNormals(normals);
                mesh.SetColors(colors);
                mesh.SetUVs(0, uv);
                mesh.SetTriangles(triangles, 0, false);
                mesh.bounds = bounds;
                if (owner.Bones.Length > 1)
                {
                    var weights = new BoneWeight[vertices.Length];
                    for (int i = 0; i < weights.Length; i++)
                    {
                        weights[i].boneIndex0 = bones[i];
                        weights[i].weight0 = 1f;
                    }
                    mesh.boneWeights = weights;
                    var bind = new Matrix4x4[owner.Bones.Length];
                    for (int i = 0; i < bind.Length; i++) bind[i] = Matrix4x4.Translate(-owner.Bones[i].position);
                    mesh.bindposes = bind;
                }
                return mesh;
            }
        }

        public string Name { get; private set; }
        public Bone[] Bones { get; private set; }
        public Socket[] Sockets { get; private set; }
        public Part[] Parts { get; private set; }
        public Bounds Bounds { get; private set; }

        public int BoneIndex(string name)
        {
            for (int i = 0; i < Bones.Length; i++)
                if (Bones[i].name == name) return i;
            return -1;
        }

        /// <summary>Имя кости, к которой привязан сокет. Пустая строка — такого сокета нет.</summary>
        public string SocketBone(string socket)
        {
            for (int i = 0; i < Sockets.Length; i++)
                if (Sockets[i].name == socket) return Bones[Sockets[i].bone].name;
            return "";
        }

        /// <summary>
        /// Какого цвета ладонь персонажа: средний цвет кисти, а если она не отдельная — нижней части руки.
        /// Нужен огромной руке великана, чтобы она подходила к его коже, а не к одежде.
        /// </summary>
        public Color HandColor(Color fallback)
        {
            int bone = BoneIndex("handR");
            bool whole = bone >= 0;
            if (!whole) bone = BoneIndex("armR");
            if (bone < 0) return fallback;
            foreach (Part p in Parts)
            {
                if (p.kind != MeshKind.Lit) continue;
                float low = float.MaxValue, high = float.MinValue;
                for (int i = 0; i < p.vertices.Length; i++)
                {
                    if (p.bones[i] != bone) continue;
                    low = Mathf.Min(low, p.vertices[i].y);
                    high = Mathf.Max(high, p.vertices[i].y);
                }
                float limit = whole ? high : Mathf.Lerp(low, high, 0.3f);
                Color sum = Color.clear;
                int n = 0;
                for (int i = 0; i < p.vertices.Length; i++)
                {
                    if (p.bones[i] != bone || p.vertices[i].y > limit) continue;
                    sum += p.colors[i];
                    n++;
                }
                if (n > 0) return new Color(sum.r / n, sum.g / n, sum.b / n, 1f);
            }
            return fallback;
        }

        /// <summary>Та же модель в других цветах: форма и кости общие, меняются только цвета вершин.</summary>
        public ModelAsset Recolored(string name, Func<Color32, Color32> paint)
        {
            var parts = new Part[Parts.Length];
            for (int i = 0; i < parts.Length; i++)
            {
                Part p = Parts[i];
                var colors = new Color32[p.colors.Length];
                for (int k = 0; k < colors.Length; k++) colors[k] = paint(p.colors[k]);
                parts[i] = new Part
                {
                    kind = p.kind, vertices = p.vertices, normals = p.normals, colors = colors, uv = p.uv, bones = p.bones, triangles = p.triangles, bounds = p.bounds
                };
            }
            return new ModelAsset { Name = name, Bones = Bones, Sockets = Sockets, Parts = parts, Bounds = Bounds };
        }

        public static ModelAsset Parse(string name, byte[] data)
        {
            using (var r = new BinaryReader(new MemoryStream(data, false), Encoding.UTF8))
            {
                if (r.ReadByte() != 'M' || r.ReadByte() != 'M' || r.ReadByte() != 'D' || r.ReadByte() != '2')
                    throw new InvalidDataException("Файл модели повреждён: " + name);
                var asset = new ModelAsset { Name = name };
                asset.Bones = new Bone[r.ReadUInt16()];
                for (int i = 0; i < asset.Bones.Length; i++)
                    asset.Bones[i] = new Bone { name = ReadName(r), parent = r.ReadInt16(), position = ReadVector(r) };
                asset.Sockets = new Socket[r.ReadUInt16()];
                for (int i = 0; i < asset.Sockets.Length; i++)
                    asset.Sockets[i] = new Socket { name = ReadName(r), bone = r.ReadInt16(), position = ReadVector(r) };
                asset.Parts = new Part[r.ReadByte()];
                for (int i = 0; i < asset.Parts.Length; i++)
                {
                    asset.Parts[i] = ReadPart(r);
                    if (i == 0) asset.Bounds = asset.Parts[i].bounds;
                    else
                    {
                        Bounds b = asset.Bounds;
                        b.Encapsulate(asset.Parts[i].bounds);
                        asset.Bounds = b;
                    }
                }
                return asset;
            }
        }

        private static string ReadName(BinaryReader r)
        {
            return Encoding.UTF8.GetString(r.ReadBytes(r.ReadByte()));
        }

        private static Vector3 ReadVector(BinaryReader r)
        {
            float x = r.ReadSingle(), y = r.ReadSingle(), z = r.ReadSingle();
            return new Vector3(x, y, z);
        }

        private static Part ReadPart(BinaryReader r)
        {
            var part = new Part { kind = (MeshKind)r.ReadByte() };
            int count = (int)r.ReadUInt32(), indices = (int)r.ReadUInt32();
            Vector3 lo = ReadVector(r), hi = ReadVector(r), size = hi - lo;
            part.vertices = new Vector3[count];
            part.normals = new Vector3[count];
            part.colors = new Color32[count];
            part.uv = new Vector4[count];
            part.bones = new byte[count];
            const float U16 = 1f / 65535f, U8 = 1f / 255f, S8 = 1f / 127f;
            // Данные лежат столбцами, а числа в них записаны как разность с предыдущим: так файл вдвое лучше сжимается.
            byte[] b = r.ReadBytes(count * 20);
            int n = count, x = 0, y = 0, z = 0, u = 0, v = 0, red = 0, green = 0, blue = 0;
            for (int i = 0; i < n; i++)
            {
                x = x + (b[i] | b[n + i] << 8) & 0xffff;
                y = y + (b[2 * n + i] | b[3 * n + i] << 8) & 0xffff;
                z = z + (b[4 * n + i] | b[5 * n + i] << 8) & 0xffff;
                red = red + b[10 * n + i] & 255;
                green = green + b[11 * n + i] & 255;
                blue = blue + b[12 * n + i] & 255;
                u = u + (b[16 * n + i] | b[17 * n + i] << 8) & 0xffff;
                v = v + (b[18 * n + i] | b[19 * n + i] << 8) & 0xffff;
                part.vertices[i] = new Vector3(lo.x + size.x * (x * U16), lo.y + size.y * (y * U16), lo.z + size.z * (z * U16));
                part.normals[i] = new Vector3((sbyte)b[6 * n + i] * S8, (sbyte)b[7 * n + i] * S8, (sbyte)b[8 * n + i] * S8);
                part.bones[i] = b[9 * n + i];
                part.colors[i] = new Color32((byte)red, (byte)green, (byte)blue, b[13 * n + i]);
                part.uv[i] = new Vector4(u * U16, v * U16, b[14 * n + i] * U8, b[15 * n + i] * U8);
            }
            b = r.ReadBytes(indices * 2);
            part.triangles = new int[indices];
            for (int i = 0, last = 0; i < indices; i++) part.triangles[i] = last = last + (b[i] | b[indices + i] << 8) & 0xffff;
            var bounds = new Bounds();
            bounds.SetMinMax(lo, hi);
            part.bounds = bounds;
            return part;
        }
    }
}
