using UnityEngine;

namespace MonsterMart.Game
{
    /// <summary>Кадры пиксельных экранов. Порядок совпадает с Tools/Art/faces.py.</summary>
    public enum FaceFrame
    {
        Normal, Blink, Happy, Surprised, Sleepy, Laugh, Scared, Proud,
        Annoyed, Suspicious, Stars, Turbo, Talk, Hearts, LookLeft, LookRight,
        RobotNormal, RobotBlink, RobotHappy, RobotAngry, RegisterSale, RegisterWait, RegisterDone, RegisterStar
    }

    public static class PixelFace
    {
        private const int Columns = 8, Rows = 4;

        /// <summary>Смещение и размер кадра в атласе для параметра _Cell.</summary>
        public static Vector4 Cell(FaceFrame frame)
        {
            int i = (int)frame;
            return new Vector4((i % Columns) / (float)Columns, 1f - (i / Columns + 1) / (float)Rows, 1f / Columns, 1f / Rows);
        }

        public static void Show(ModelInstance model, FaceFrame frame)
        {
            model.SetVector(MeshKind.Screen, Materials.Cell, Cell(frame));
        }
    }
}
