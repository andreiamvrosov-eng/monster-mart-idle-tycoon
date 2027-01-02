package com.novagames.monstermart;

import static org.junit.Assert.assertArrayEquals;
import static org.junit.Assert.assertEquals;
import static org.junit.Assert.assertFalse;
import static org.junit.Assert.assertNotNull;
import static org.junit.Assert.assertNotSame;
import static org.junit.Assert.assertNull;
import static org.junit.Assert.assertSame;
import static org.junit.Assert.assertTrue;
import static org.robolectric.Shadows.shadowOf;

import android.app.Activity;
import android.app.AlarmManager;
import android.app.Notification;
import android.app.NotificationManager;
import android.app.PendingIntent;
import android.content.Context;
import android.content.Intent;
import android.content.pm.ActivityInfo;
import android.content.pm.PackageInfo;
import android.content.pm.PackageManager;
import android.database.Cursor;
import android.graphics.Insets;
import android.graphics.Rect;
import android.net.Uri;
import android.os.Build;
import android.os.Looper;
import android.provider.OpenableColumns;
import android.provider.Settings;
import android.util.Base64;
import android.view.View;
import android.view.ViewGroup;
import android.view.WindowInsets;
import android.webkit.ValueCallback;
import android.webkit.WebResourceRequest;
import android.webkit.WebResourceResponse;
import android.webkit.WebSettings;
import android.webkit.WebView;
import android.webkit.WebViewClient;
import android.widget.Button;
import android.widget.TextView;

import java.io.ByteArrayOutputStream;
import java.io.File;
import java.io.FileNotFoundException;
import java.io.IOException;
import java.io.InputStream;
import java.lang.reflect.Method;
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import java.util.Collections;
import java.util.List;
import java.util.Map;

import org.junit.After;
import org.junit.Before;
import org.junit.Test;
import org.junit.runner.RunWith;
import org.robolectric.Robolectric;
import org.robolectric.RobolectricTestRunner;
import org.robolectric.RuntimeEnvironment;
import org.robolectric.android.controller.ActivityController;
import org.robolectric.annotation.Config;
import org.robolectric.shadows.ShadowAlarmManager;
import org.robolectric.shadows.ShadowNotificationManager;
import org.robolectric.shadows.ShadowWebSettings;
import org.robolectric.shadows.ShadowWebView;

/**
 * Проверки оболочки на настоящих библиотеках Android разных версий, от самой старой поддерживаемой до самой новой.
 * Ресурсы, манифест и файлы игры берутся из готового APK. Браузер внутри приложения здесь ненастоящий: он только
 * запоминает, что ему велели. Запуск: python3 Tools/Android/check.py
 */
@RunWith(RobolectricTestRunner.class)
@Config(sdk = {26, 28, 30, 31, 33, 35, 36})
public final class ShellTest {
    private static final String PAGE = "https://appassets.androidplatform.net/index.html";
    private ActivityController<MainActivity> controller;
    private MainActivity game;

    @Before
    public void open() {
        ShadowWebSettings.setDefaultUserAgent("Mozilla/5.0 (Linux; Android 10) AppleWebKit/537.36 (KHTML, like Gecko) Version/4.0 Chrome/131.0.0.0 Mobile Safari/537.36");
        controller = Robolectric.buildActivity(MainActivity.class);
        game = controller.setup().get();
    }

    @After
    public void close() {
        if (!game.isDestroyed()) controller.pause().stop().destroy();
    }

    // Запуск --------------------------------------------------------------------------------

    @Test
    public void startsAndOpensTheGame() {
        WebView web = web();
        assertNotNull("игра не открылась", web);
        assertEquals(PAGE, shadowOf(web).getLastLoadedUrl());
        assertTrue(web.getSettings().getJavaScriptEnabled());
        assertFalse("страница не должна читать файлы телефона", web.getSettings().getAllowFileAccess());
        assertFalse("страница не должна читать чужие данные", web.getSettings().getAllowContentAccess());
        assertEquals(100, web.getSettings().getTextZoom());
        assertEquals(ViewGroup.LayoutParams.MATCH_PARENT, web.getLayoutParams().height);
        assertNotNull(bridge());
        assertFalse(game.isFinishing());
    }

    @Test
    public void manifestIsReadByThisAndroid() throws Exception {
        PackageInfo about = game.getPackageManager().getPackageInfo(game.getPackageName(), PackageManager.GET_ACTIVITIES | PackageManager.GET_RECEIVERS | PackageManager.GET_PROVIDERS | PackageManager.GET_PERMISSIONS);
        assertEquals("com.novagames.monstermart", about.packageName);
        assertEquals(1, about.activities.length);
        assertEquals(ActivityInfo.SCREEN_ORIENTATION_PORTRAIT, about.activities[0].screenOrientation);
        assertFalse(about.receivers[0].exported);
        assertFalse(about.providers[0].exported);
        assertArrayEquals(new String[] {"android.permission.INTERNET", "android.permission.POST_NOTIFICATIONS"}, about.requestedPermissions);
        Intent start = game.getPackageManager().getLaunchIntentForPackage(game.getPackageName());
        assertNotNull("значка игры нет среди приложений", start);
        assertEquals(MainActivity.class.getName(), start.getComponent().getClassName());
    }

    // Файлы игры ----------------------------------------------------------------------------

    @Test
    public void givesThePageItsFilesAndNothingElse() throws Exception {
        WebViewClient files = files();
        WebResourceResponse page = files.shouldInterceptRequest(web(), request(PAGE));
        assertEquals(200, page.getStatusCode());
        assertEquals("text/html", page.getMimeType());
        String html = new String(all(page.getData()), StandardCharsets.UTF_8);
        assertTrue(html.contains("Monster Mart"));
        int seen = 0;
        for (String name : game.getAssets().list("game")) {
            if (game.getAssets().list("game/" + name).length > 0) continue;
            WebResourceResponse file = files.shouldInterceptRequest(web(), request("https://appassets.androidplatform.net/" + name));
            assertEquals(name, 200, file.getStatusCode());
            assertTrue(name, all(file.getData()).length > 0);
            seen++;
        }
        assertTrue("в приложении нет файлов игры", seen >= 3);
        assertEquals("text/javascript", files.shouldInterceptRequest(web(), request("https://appassets.androidplatform.net/main.js")).getMimeType());
        for (String wrong : new String[] {"https://appassets.androidplatform.net/no-such-file.txt", "https://appassets.androidplatform.net/", "http://appassets.androidplatform.net/index.html",
                "https://example.com/index.html", "https://appassets.androidplatform.net/../../AndroidManifest.xml", "file:///etc/hosts", "content://contacts/people"}) {
            WebResourceResponse none = files.shouldInterceptRequest(web(), request(wrong));
            assertEquals(wrong, 404, none.getStatusCode());
            assertEquals(wrong, 0, all(none.getData()).length);
        }
        assertTrue("чужая страница не должна открываться в игре", files.shouldOverrideUrlLoading(web(), request("https://example.com/")));
        assertFalse(files.shouldOverrideUrlLoading(web(), request(PAGE)));
    }

    // Сохранения ----------------------------------------------------------------------------

    @Test
    public void keepsSavesOnDisk() throws Exception {
        String save = "{\"format\":1,\"text\":\"Босс, příšerka, 怪物 🦖\"}";
        call("write", "file:saves/release/save.json", save);
        call("write", "prefs", "set.language=en");
        controller.pause().stop();      // игра свёрнута: всё обязано быть на диске
        File file = new File(game.getExternalFilesDir(null), "saves/release/save.json");
        assertEquals(save, new String(Files.readAllBytes(file.toPath()), StandardCharsets.UTF_8));
        assertFalse(new File(file.getPath() + ".new").exists());
        controller.destroy();

        controller = Robolectric.buildActivity(MainActivity.class);
        game = controller.setup().get();
        assertEquals("file:saves/release/save.json\nprefs\n", call("list"));
        assertEquals(save, call("read", "file:saves/release/save.json"));
        assertEquals("set.language=en", call("read", "prefs"));
        call("remove", "file:saves/release/save.json");
        controller.pause().stop();
        assertFalse(file.exists());
    }

    @Test
    public void refusesForeignPaths() throws Exception {
        File outside = new File(game.getFilesDir().getParentFile(), "stolen.txt");
        for (String key : new String[] {"file:saves/../../stolen.txt", "file:../stolen.txt", "file:/etc/hosts", "stolen.txt", "", "file:saves/", "file:saves/a/../../b", "file:saves/a\u0000b"}) {
            call("write", key, "x");
            assertNull(key, call("read", key));
        }
        controller.pause().stop();
        assertFalse(outside.exists());
        assertEquals("", call("list"));
    }

    // Экран ---------------------------------------------------------------------------------

    @Test
    @SuppressWarnings("deprecation")
    public void tellsTheGameAboutTheCameraCutout() throws Exception {
        WindowInsets insets;
        if (Build.VERSION.SDK_INT >= 30) insets = new WindowInsets.Builder().setInsets(WindowInsets.Type.statusBars(), Insets.of(0, 96, 0, 0)).setInsets(WindowInsets.Type.navigationBars(), Insets.of(0, 0, 0, 48)).build();
        else insets = (WindowInsets) WindowInsets.class.getConstructor(Rect.class).newInstance(new Rect(0, 96, 0, 48));
        root().dispatchApplyWindowInsets(insets);
        assertEquals("window.monsterMart&&monsterMart.insets(0,96,0,48)", shadowOf(web()).getLastEvaluatedJavascript());
        String about = (String) call("info");
        assertTrue(about, about.contains("\"insets\":[0,96,0,48]"));
        assertTrue(about, about.matches("\\{\"memory\":\\d+,\"cores\":\\d+,\"language\":\"[a-z]+\",\"insets\":\\[0,96,0,48]}"));
        controller.windowFocusChanged(true);
    }

    @Test
    public void pausesAndResumesTheGame() {
        controller.pause();
        assertEquals("window.monsterMart&&monsterMart.pause(true)", shadowOf(web()).getLastEvaluatedJavascript());
        assertTrue(shadowOf(web()).wasOnPauseCalled());
        controller.stop().restart().start().resume();
        assertEquals("window.monsterMart&&monsterMart.pause(false)", shadowOf(web()).getLastEvaluatedJavascript());
        assertTrue(shadowOf(web()).wasOnResumeCalled());
    }

    // Кнопка «Назад» ------------------------------------------------------------------------

    @Test
    @SuppressWarnings("deprecation")
    public void backAsksTheGameFirst() {
        game.onBackPressed();
        ValueCallback<String> answer = shadowOf(web()).getLastEvaluatedJavascriptCallback();
        assertEquals("!!(window.monsterMart&&monsterMart.back())", shadowOf(web()).getLastEvaluatedJavascript());
        answer.onReceiveValue("true");
        assertFalse("игра закрыла окно сама, выходить рано", game.isFinishing());
        answer.onReceiveValue("false");
        assertTrue("игра ещё не загрузилась: «Назад» должна выходить", game.isFinishing());
    }

    @Test
    public void quitClosesTheGame() throws Exception {
        call("quit");
        shadowOf(Looper.getMainLooper()).idle();
        assertTrue(game.isFinishing());
    }

    // Нехватка памяти -----------------------------------------------------------------------

    @Test
    public void reopensAfterTheBrowserCrashes() {
        WebView first = web();
        assertTrue(files().onRenderProcessGone(first, null));
        WebView second = web();
        assertNotNull(second);
        assertNotSame(first, second);
        assertEquals(PAGE, shadowOf(second).getLastLoadedUrl());
        assertTrue(shadowOf(first).wasDestroyCalled());
        assertFalse(game.isFinishing());
        // Второй раз подряд: выходим, а не перезапускаемся без конца.
        assertTrue(files().onRenderProcessGone(second, null));
        assertTrue(game.isFinishing());
    }

    // Напоминание о подарке -----------------------------------------------------------------

    @Test
    public void remindsAboutTheGift() throws Exception {
        ShadowAlarmManager alarms = shadowOf((AlarmManager) game.getSystemService(Context.ALARM_SERVICE));
        NotificationManager manager = (NotificationManager) game.getSystemService(Context.NOTIFICATION_SERVICE);
        assertEquals(2, call("noticeState"));
        long before = System.currentTimeMillis();
        call("notice", 3600, "Your daily gift is ready", "Byte is guarding it");
        assertEquals(1, alarms.getScheduledAlarms().size());
        ShadowAlarmManager.ScheduledAlarm alarm = alarms.getScheduledAlarms().get(0);
        assertEquals(AlarmManager.RTC_WAKEUP, alarm.getType());
        assertEquals(before + 3600000, alarm.getTriggerAtMs(), 60000);
        // Повторный вызов переносит напоминание, а не добавляет второе.
        call("notice", 7200, "Your daily gift is ready", "Byte is guarding it");
        assertEquals(1, alarms.getScheduledAlarms().size());

        PendingIntent action = alarms.getScheduledAlarms().get(0).operation;
        assertNotNull(action);
        action.send();
        shadowOf(Looper.getMainLooper()).idle();
        List<Notification> shown = shadowOf(manager).getAllNotifications();
        assertEquals("напоминание не появилось", 1, shown.size());
        Notification one = shown.get(0);
        assertEquals("Your daily gift is ready", one.extras.getCharSequence(Notification.EXTRA_TITLE).toString());
        assertEquals("Byte is guarding it", one.extras.getCharSequence(Notification.EXTRA_TEXT).toString());
        assertEquals("gift", one.getChannelId());
        assertNotNull(manager.getNotificationChannel("gift"));
        assertTrue((one.flags & Notification.FLAG_AUTO_CANCEL) != 0);
        assertEquals(MainActivity.class.getName(), shadowOf(one.contentIntent).getSavedIntent().getComponent().getClassName());

        call("notice", 0, "", "");
        assertEquals(0, alarms.getScheduledAlarms().size());
        assertEquals(0, shadowOf(manager).getAllNotifications().size());
    }

    @Test
    public void asksForNoticesOnlyWhenThePlayerWants() throws Exception {
        ShadowNotificationManager notices = shadowOf((NotificationManager) game.getSystemService(Context.NOTIFICATION_SERVICE));
        assertNull("разрешение не должно спрашиваться само", shadowOf(game).getLastRequestedPermission());
        notices.setNotificationsEnabled(false);
        assertEquals(1, call("noticeState"));
        call("noticeAsk");
        shadowOf(Looper.getMainLooper()).idle();
        if (Build.VERSION.SDK_INT >= 33) {
            assertArrayEquals(new String[] {"android.permission.POST_NOTIFICATIONS"}, shadowOf(game).getLastRequestedPermission().requestedPermissions);
            // Телефон отказал сразу, не спросив игрока: открываем настройки.
            game.onRequestPermissionsResult(1, new String[] {"android.permission.POST_NOTIFICATIONS"}, new int[] {PackageManager.PERMISSION_DENIED});
        }
        Intent settings = shadowOf(game).getNextStartedActivity();
        assertNotNull(settings);
        assertEquals(Settings.ACTION_APP_NOTIFICATION_SETTINGS, settings.getAction());
        assertEquals(game.getPackageName(), settings.getStringExtra(Settings.EXTRA_APP_PACKAGE));
    }

    // «Поделиться» --------------------------------------------------------------------------

    @Test
    public void sharesOnlyThePhoto() throws Exception {
        byte[] photo = new byte[70000];
        for (int i = 0; i < photo.length; i++) photo[i] = (byte) (i * 31);
        photo[0] = (byte) 0xFF;
        photo[1] = (byte) 0xD8;
        assertEquals(true, call("share", Base64.encodeToString(photo, Base64.NO_WRAP), "My monster store"));
        shadowOf(Looper.getMainLooper()).idle();
        Intent chooser = shadowOf(game).getNextStartedActivity();
        assertEquals(Intent.ACTION_CHOOSER, chooser.getAction());
        Intent send = chooser.getParcelableExtra(Intent.EXTRA_INTENT);
        assertEquals(Intent.ACTION_SEND, send.getAction());
        assertEquals("image/jpeg", send.getType());
        assertEquals("My monster store", send.getStringExtra(Intent.EXTRA_TEXT));
        assertTrue((send.getFlags() & Intent.FLAG_GRANT_READ_URI_PERMISSION) != 0);
        Uri where = send.getParcelableExtra(Intent.EXTRA_STREAM);
        assertEquals("content", where.getScheme());
        assertEquals("com.novagames.monstermart.photos", where.getAuthority());
        assertEquals(where, send.getClipData().getItemAt(0).getUri());

        PhotoProvider provider = Robolectric.buildContentProvider(PhotoProvider.class).create("com.novagames.monstermart.photos").get();
        try (InputStream in = new android.os.ParcelFileDescriptor.AutoCloseInputStream(provider.openFile(where, "r"))) {
            assertArrayEquals(photo, all(in));
        }
        assertEquals("image/jpeg", provider.getType(where));
        try (Cursor about = provider.query(where, null, null, null, null)) {
            assertTrue(about.moveToFirst());
            assertEquals(photo.length, about.getLong(about.getColumnIndex(OpenableColumns.SIZE)));
            assertTrue(about.getString(about.getColumnIndex(OpenableColumns.DISPLAY_NAME)).endsWith(".jpg"));
        }
        refuses(provider, where, "w");
        refuses(provider, Uri.parse("content://com.novagames.monstermart.photos/..%2F..%2Ffiles%2Fprefs.txt"), "r");
        refuses(provider, Uri.parse("content://com.novagames.monstermart.photos/prefs.txt"), "r");
        assertEquals("пустым снимком делиться нечем", false, call("share", "", "text"));
        assertEquals(false, call("share", Base64.encodeToString("это не снимок".getBytes(StandardCharsets.UTF_8), Base64.NO_WRAP), "text"));
        shadowOf(Looper.getMainLooper()).idle();
        assertNull(shadowOf(game).getNextStartedActivity());
    }

    // Точное время и отклик -----------------------------------------------------------------

    @Test
    public void answersWhenThereIsNoInternet() throws Exception {
        call("time", 7);
        for (int i = 0; i < 400 && !"window.monsterMart&&monsterMart.time(7,0,0)".equals(shadowOf(web()).getLastEvaluatedJavascript()); i++) {
            Thread.sleep(25);
            shadowOf(Looper.getMainLooper()).idle();
        }
        assertEquals("window.monsterMart&&monsterMart.time(7,0,0)", shadowOf(web()).getLastEvaluatedJavascript());
    }

    @Test
    public void vibratesWithoutPermission() throws Exception {
        for (int kind = 0; kind < 20; kind++) call("haptic", kind);
        shadowOf(Looper.getMainLooper()).idle();
    }

    // Старый системный браузер --------------------------------------------------------------

    @Test
    public void explainsWhenTheBrowserIsTooOld() {
        controller.pause().stop().destroy();
        ShadowWebSettings.setDefaultUserAgent("Mozilla/5.0 (Linux; Android 8.0.0) AppleWebKit/537.36 (KHTML, like Gecko) Version/4.0 Chrome/58.0.3029.125 Mobile Safari/537.36");
        controller = Robolectric.buildActivity(MainActivity.class);
        game = controller.setup().get();
        assertNull("игра не должна запускаться в старом браузере", web());
        ViewGroup box = (ViewGroup) root().getChildAt(0);
        assertEquals(game.getString(R.string.old_engine), ((TextView) box.getChildAt(0)).getText().toString());
        Button update = (Button) box.getChildAt(1);
        update.performClick();
        assertTrue(shadowOf(game).getNextStartedActivity().getData().toString().startsWith("market://details?id="));
        controller.pause().resume();
        game.onWindowFocusChanged(true);
    }

    @Test
    @Config(qualifiers = "ru")
    public void speaksRussian() {
        assertEquals("Monster Mart", game.getString(R.string.app_name));
        assertTrue(game.getString(R.string.old_engine), game.getString(R.string.old_engine).matches(".*[а-яё].*"));
    }

    // Помощники -----------------------------------------------------------------------------

    private ViewGroup root() { return (ViewGroup) ((ViewGroup) game.findViewById(android.R.id.content)).getChildAt(0); }

    private WebView web() {
        ViewGroup root = root();
        for (int i = 0; i < root.getChildCount(); i++) {
            View view = root.getChildAt(i);
            if (view instanceof WebView) return (WebView) view;
        }
        return null;
    }

    private WebViewClient files() { return shadowOf(web()).getWebViewClient(); }

    private Object bridge() { return shadowOf(web()).getJavascriptInterface("MonsterMartApp"); }

    /** Вызов со страницы: метод обязан быть открыт ей явно. */
    private Object call(String name, Object... values) throws Exception {
        Object bridge = bridge();
        for (Method method : bridge.getClass().getDeclaredMethods()) {
            if (!method.getName().equals(name) || method.getParameterCount() != values.length) continue;
            assertNotNull(name, method.getAnnotation(android.webkit.JavascriptInterface.class));
            method.setAccessible(true);
            return method.invoke(bridge, values);
        }
        throw new AssertionError("нет метода " + name);
    }

    private static void refuses(PhotoProvider provider, Uri uri, String mode) {
        try {
            provider.openFile(uri, mode);
            throw new AssertionError("файл отдан: " + uri);
        } catch (FileNotFoundException right) {
            assertNotNull(right);
        }
    }

    private static byte[] all(InputStream in) throws IOException {
        ByteArrayOutputStream out = new ByteArrayOutputStream();
        byte[] part = new byte[65536];
        for (int n; (n = in.read(part)) > 0; ) out.write(part, 0, n);
        return out.toByteArray();
    }

    private static WebResourceRequest request(String url) {
        return new WebResourceRequest() {
            @Override public Uri getUrl() { return Uri.parse(url); }
            @Override public boolean isForMainFrame() { return PAGE.equals(url); }
            @Override public boolean isRedirect() { return false; }
            @Override public boolean hasGesture() { return false; }
            @Override public String getMethod() { return "GET"; }
            @Override public Map<String, String> getRequestHeaders() { return Collections.emptyMap(); }
        };
    }
}
