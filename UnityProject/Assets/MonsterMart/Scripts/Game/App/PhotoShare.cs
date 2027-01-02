using System;
using System.Collections;
using UnityEngine;

namespace MonsterMart.Game
{
    /// <summary>Чем закончилась просьба поделиться снимком.</summary>
    public enum ShareResult { Opened, Saved, Cancelled, Failed }

    /// <summary>
    /// Отдаёт снимок магазина системному окну «Поделиться». Кому и куда его отправить, решает игрок:
    /// игра ничего не публикует сама, не просит разрешений и не видит контактов.
    /// </summary>
    public static class PhotoShare
    {
        /// <summary>Качество сжатия снимка, проценты.</summary>
        private const int Quality = 92;

        /// <summary>Здесь есть системное окно «Поделиться».</summary>
        public static bool Available
        {
            get
            {
#if MM_LIGHT
                return PreviewDevice.CanShare;
#elif UNITY_ANDROID && !UNITY_EDITOR
                return Api >= 29;
#else
                return true;
#endif
            }
        }

        /// <summary>Снять экран выше нижней полосы (её высота в точках экрана) и предложить отправить снимок.</summary>
        public static void Share(MonoBehaviour runner, int bar, string text, Action<ShareResult> done)
        {
#if MM_LIGHT
            // Сборка без Unity: снимок и окно — дело оболочки.
            PreviewDevice.Share(bar, text, code => done((ShareResult)code));
#else
            runner.StartCoroutine(Take(bar, text, done));
#endif
        }

#if !MM_LIGHT
        private static IEnumerator Take(int bar, string text, Action<ShareResult> done)
        {
            yield return new WaitForEndOfFrame();
            int height = Mathf.Max(16, Screen.height - bar);
            var shot = new Texture2D(Screen.width, height, TextureFormat.RGB24, false);
            shot.ReadPixels(new Rect(0f, bar, Screen.width, height), 0, 0);
            shot.Apply();
            byte[] file = shot.EncodeToJPG(Quality);
            UnityEngine.Object.Destroy(shot);
            ShareResult result;
            try { result = Send(file, text); }
            catch (Exception e)
            {
                Debug.LogWarning("Снимок не отправлен: " + e.Message);
                result = ShareResult.Failed;
            }
            done(result);
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        private static int Api
        {
            get { using (var version = new AndroidJavaClass("android.os.Build$VERSION")) return version.GetStatic<int>("SDK_INT"); }
        }

        /// <summary>Кладёт снимок в галерею телефона (с Android 10 разрешение для этого не нужно) и открывает выбор приложения.</summary>
        private static ShareResult Send(byte[] file, string text)
        {
            using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (AndroidJavaObject activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
            using (AndroidJavaObject resolver = activity.Call<AndroidJavaObject>("getContentResolver"))
            using (var images = new AndroidJavaClass("android.provider.MediaStore$Images$Media"))
            using (AndroidJavaObject gallery = images.GetStatic<AndroidJavaObject>("EXTERNAL_CONTENT_URI"))
            using (var about = new AndroidJavaObject("android.content.ContentValues"))
            {
                about.Call("put", "_display_name", "MonsterMart-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".jpg");
                about.Call("put", "mime_type", "image/jpeg");
                about.Call("put", "relative_path", "Pictures/Monster Mart");
                using (AndroidJavaObject place = resolver.Call<AndroidJavaObject>("insert", gallery, about))
                {
                    if (place == null) return ShareResult.Failed;
                    using (AndroidJavaObject stream = resolver.Call<AndroidJavaObject>("openOutputStream", place))
                    {
                        stream.Call("write", (sbyte[])(Array)file);
                        stream.Call("close");
                    }
                    using (var intent = new AndroidJavaObject("android.content.Intent", "android.intent.action.SEND"))
                    using (var words = new AndroidJavaClass("android.content.Intent"))
                    {
                        intent.Call<AndroidJavaObject>("setType", "image/jpeg").Dispose();
                        intent.Call<AndroidJavaObject>("putExtra", "android.intent.extra.STREAM", place).Dispose();
                        intent.Call<AndroidJavaObject>("putExtra", "android.intent.extra.TEXT", text).Dispose();
                        intent.Call<AndroidJavaObject>("addFlags", 1).Dispose();
                        using (AndroidJavaObject chooser = words.CallStatic<AndroidJavaObject>("createChooser", intent, Application.productName))
                            activity.Call("startActivity", chooser);
                    }
                }
            }
            return ShareResult.Opened;
        }
#else
        /// <summary>В редакторе окна «Поделиться» нет: снимок ложится рядом с сохранением.</summary>
        private static ShareResult Send(byte[] file, string text)
        {
            string path = System.IO.Path.Combine(Application.persistentDataPath, "photo.jpg");
            System.IO.File.WriteAllBytes(path, file);
            Debug.Log("Снимок: " + path + "\n" + text);
            return ShareResult.Saved;
        }
#endif
#endif
    }
}
