using System.Collections.Generic;
using System.Xml;

namespace MonsterMart.EditorTools
{
    /// <summary>Правка AndroidManifest.xml.</summary>
    public static class ManifestRules
    {
        private const string Android = "http://schemas.android.com/apk/res/android", Tools = "http://schemas.android.com/tools";

        /// <summary>Удаляет просьбы о разрешениях из этого файла.</summary>
        public static void Remove(XmlDocument xml, ICollection<string> permissions)
        {
            XmlNodeList children = xml.DocumentElement.ChildNodes;
            for (int i = children.Count - 1; i >= 0; i--)
            {
                var node = children[i] as XmlElement;
                if (node == null || !node.Name.StartsWith("uses-permission")) continue;
                if (permissions.Contains(node.GetAttribute("name", Android))) xml.DocumentElement.RemoveChild(node);
            }
        }

        /// <summary>Запрещает разрешения во всём приложении: даже если их попросит подключённая библиотека, в игру они не попадут.</summary>
        public static void Forbid(XmlDocument xml, IEnumerable<string> permissions)
        {
            XmlElement root = xml.DocumentElement;
            root.SetAttribute("xmlns:tools", Tools);
            foreach (string name in permissions)
            {
                XmlElement node = xml.CreateElement("uses-permission");
                node.Attributes.Append(Attribute(xml, "android", "name", Android, name));
                node.Attributes.Append(Attribute(xml, "tools", "node", Tools, "remove"));
                root.AppendChild(node);
            }
        }

        private static XmlAttribute Attribute(XmlDocument xml, string prefix, string name, string space, string value)
        {
            XmlAttribute a = xml.CreateAttribute(prefix, name, space);
            a.Value = value;
            return a;
        }
    }
}
