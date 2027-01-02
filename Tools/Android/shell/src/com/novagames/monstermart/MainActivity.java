package com.novagames.monstermart;

import android.Manifest;
import android.annotation.SuppressLint;
import android.app.Activity;
import android.app.ActivityManager;
import android.content.ActivityNotFoundException;
import android.content.ClipData;
import android.content.Intent;
import android.content.pm.ApplicationInfo;
import android.content.pm.PackageInfo;
import android.content.pm.PackageManager;
import android.graphics.Insets;
import android.media.AudioManager;
import android.net.Uri;
import android.os.Build;
import android.os.Bundle;
import android.os.SystemClock;
import android.provider.Settings;
import android.util.Base64;
import android.view.DisplayCutout;
import android.view.Gravity;
import android.view.View;
import android.view.ViewGroup;
import android.view.Window;
import android.view.WindowInsets;
import android.view.WindowInsetsController;
import android.view.WindowManager;
import android.webkit.JavascriptInterface;
import android.webkit.RenderProcessGoneDetail;
import android.webkit.WebResourceRequest;
import android.webkit.WebResourceResponse;
import android.webkit.WebSettings;
import android.webkit.WebView;
import android.webkit.WebViewClient;
import android.widget.Button;
import android.widget.FrameLayout;
import android.widget.LinearLayout;
import android.widget.TextView;
import android.window.OnBackInvokedDispatcher;

import java.io.ByteArrayInputStream;
import java.io.IOException;
import java.io.InputStream;
import java.net.HttpURLConnection;
import java.net.URL;
import java.util.Collections;
import java.util.Locale;
import java.util.regex.Matcher;
import java.util.regex.Pattern;

/**
 * Оболочка игры на Android: показывает её на весь экран, хранит сохранения, передаёт отклик на касания и кнопку «Назад».
 * Все файлы лежат внутри приложения, и странице закрыты любые другие адреса. В интернет приложение выходит само
 * и только за точным временем для ежедневного подарка.
 */
public final class MainActivity extends Activity {
    private static final String HOST = "appassets.androidplatform.net", PAGE = "https://" + HOST + "/index.html";
    /** Пустой ответ сервера Google, по которому телефоны проверяют связь. Время берётся из заголовка ответа. */
    private static final String CLOCK = "https://www.google.com/generate_204";
    /** С этой версии системный браузер понимает всё, что нужно игре. */
    private static final int OLDEST_ENGINE = 95;
    private static final int BACK = 0xFF171027;

    private FrameLayout root;
    private WebView web;
    private Disk disk;
    private volatile int left, top, right, bottom;
    private long crashed;

    @Override
    protected void onCreate(Bundle state) {
        super.onCreate(state);
        disk = new Disk(this);
        setVolumeControlStream(AudioManager.STREAM_MUSIC);
        prepareWindow();
        root = new FrameLayout(this);
        root.setBackgroundColor(BACK);
        root.setOnApplyWindowInsetsListener((view, insets) -> measure(insets));
        setContentView(root);
        if (Build.VERSION.SDK_INT >= 33) getOnBackInvokedDispatcher().registerOnBackInvokedCallback(OnBackInvokedDispatcher.PRIORITY_DEFAULT, this::back);
        open();
    }

    // Экран ---------------------------------------------------------------------------------

    @SuppressWarnings("deprecation")
    private void prepareWindow() {
        Window window = getWindow();
        WindowManager.LayoutParams look = window.getAttributes();
        // Игра рассчитана на 60 кадров: на экранах 90 и 120 Гц так движение ровнее, а батарея живёт дольше.
        look.preferredRefreshRate = 60f;
        if (Build.VERSION.SDK_INT >= 30) look.layoutInDisplayCutoutMode = WindowManager.LayoutParams.LAYOUT_IN_DISPLAY_CUTOUT_MODE_ALWAYS;
        else if (Build.VERSION.SDK_INT >= 28) look.layoutInDisplayCutoutMode = WindowManager.LayoutParams.LAYOUT_IN_DISPLAY_CUTOUT_MODE_SHORT_EDGES;
        window.setAttributes(look);
        if (Build.VERSION.SDK_INT >= 30) window.setDecorFitsSystemWindows(false);
        if (Build.VERSION.SDK_INT < 35) {
            window.setStatusBarColor(0);
            window.setNavigationBarColor(0);
        }
    }

    @SuppressWarnings("deprecation")
    private void hideBars() {
        if (Build.VERSION.SDK_INT >= 30) {
            WindowInsetsController bars = getWindow().getInsetsController();
            if (bars == null) return;
            bars.setSystemBarsBehavior(WindowInsetsController.BEHAVIOR_SHOW_TRANSIENT_BARS_BY_SWIPE);
            bars.hide(WindowInsets.Type.systemBars());
        } else {
            getWindow().getDecorView().setSystemUiVisibility(View.SYSTEM_UI_FLAG_IMMERSIVE_STICKY | View.SYSTEM_UI_FLAG_FULLSCREEN | View.SYSTEM_UI_FLAG_HIDE_NAVIGATION
                    | View.SYSTEM_UI_FLAG_LAYOUT_STABLE | View.SYSTEM_UI_FLAG_LAYOUT_FULLSCREEN | View.SYSTEM_UI_FLAG_LAYOUT_HIDE_NAVIGATION);
        }
    }

    /** Поля, которые заняты вырезом камеры или системными полосами: кнопки игры туда не попадут. */
    @SuppressWarnings("deprecation")
    private WindowInsets measure(WindowInsets insets) {
        if (Build.VERSION.SDK_INT >= 30) {
            Insets all = insets.getInsets(WindowInsets.Type.systemBars() | WindowInsets.Type.displayCutout());
            left = all.left;
            top = all.top;
            right = all.right;
            bottom = all.bottom;
        } else {
            left = insets.getSystemWindowInsetLeft();
            top = insets.getSystemWindowInsetTop();
            right = insets.getSystemWindowInsetRight();
            bottom = insets.getSystemWindowInsetBottom();
            DisplayCutout cutout = Build.VERSION.SDK_INT >= 28 ? insets.getDisplayCutout() : null;
            if (cutout != null) {
                left = Math.max(left, cutout.getSafeInsetLeft());
                top = Math.max(top, cutout.getSafeInsetTop());
                right = Math.max(right, cutout.getSafeInsetRight());
                bottom = Math.max(bottom, cutout.getSafeInsetBottom());
            }
        }
        tell("insets(" + left + "," + top + "," + right + "," + bottom + ")");
        return Build.VERSION.SDK_INT >= 30 ? WindowInsets.CONSUMED : insets.consumeSystemWindowInsets();
    }

    @Override
    public void onWindowFocusChanged(boolean focused) {
        super.onWindowFocusChanged(focused);
        if (focused) hideBars();
    }

    // Игра ----------------------------------------------------------------------------------

    @SuppressLint({"SetJavaScriptEnabled", "AddJavascriptInterface"})
    private void open() {
        if (engineVersion() < OLDEST_ENGINE) {
            explain();
            return;
        }
        web = new WebView(this);
        web.setBackgroundColor(BACK);
        web.setOverScrollMode(View.OVER_SCROLL_NEVER);
        web.setVerticalScrollBarEnabled(false);
        web.setHorizontalScrollBarEnabled(false);
        WebSettings settings = web.getSettings();
        settings.setJavaScriptEnabled(true);
        settings.setMediaPlaybackRequiresUserGesture(false);
        settings.setAllowFileAccess(false);
        settings.setAllowContentAccess(false);
        settings.setGeolocationEnabled(false);
        settings.setSafeBrowsingEnabled(false);
        settings.setCacheMode(WebSettings.LOAD_NO_CACHE);
        settings.setSupportZoom(false);
        settings.setTextZoom(100);
        web.addJavascriptInterface(new Bridge(), "MonsterMartApp");
        web.setWebViewClient(new Files());
        root.addView(web, new FrameLayout.LayoutParams(ViewGroup.LayoutParams.MATCH_PARENT, ViewGroup.LayoutParams.MATCH_PARENT));
        web.loadUrl(PAGE);
    }

    private void close() {
        if (web == null) return;
        root.removeView(web);
        web.destroy();
        web = null;
    }

    /** Вызывает функцию страницы, если игра уже загружена. */
    private void tell(String call) {
        if (web != null) web.evaluateJavascript("window.monsterMart&&monsterMart." + call, null);
    }

    private void back() {
        if (web == null) finish();
        else web.evaluateJavascript("!!(window.monsterMart&&monsterMart.back())", heard -> {
            // Игра ещё загружается: выходим сразу.
            if (!"true".equals(heard)) finish();
        });
    }

    @Override
    @SuppressWarnings("deprecation")
    public void onBackPressed() {
        back();
    }

    @Override
    protected void onPause() {
        super.onPause();
        if (web == null) return;
        tell("pause(true)");
        web.onPause();
    }

    @Override
    protected void onResume() {
        super.onResume();
        if (web == null) return;
        web.onResume();
        tell("pause(false)");
    }

    @Override
    protected void onStop() {
        super.onStop();
        disk.flush();
    }

    @Override
    protected void onDestroy() {
        close();
        disk.flush();
        super.onDestroy();
    }

    /** Отдаёт странице файлы из приложения. Всё остальное для неё не существует. */
    private final class Files extends WebViewClient {
        @Override
        public WebResourceResponse shouldInterceptRequest(WebView view, WebResourceRequest request) {
            Uri url = request.getUrl();
            String path = url.getPath();
            if ("https".equals(url.getScheme()) && HOST.equals(url.getHost()) && path != null) {
                try {
                    return answer(200, "OK", type(path), getAssets().open("game" + path));
                } catch (IOException ignored) {
                    // Такого файла нет: ниже обычный ответ «не найдено».
                }
            }
            return answer(404, "Not Found", "text/plain", new ByteArrayInputStream(new byte[0]));
        }

        private WebResourceResponse answer(int code, String reason, String type, InputStream data) {
            return new WebResourceResponse(type, type.startsWith("text/") ? "utf-8" : null, code, reason, Collections.singletonMap("Cache-Control", "no-store"), data);
        }

        private String type(String path) {
            switch (path.substring(path.lastIndexOf('.') + 1)) {
                case "html": return "text/html";
                case "js": return "text/javascript";
                case "wasm": return "application/wasm";
                case "png": return "image/png";
                default: return "application/octet-stream";
            }
        }

        @Override
        public boolean shouldOverrideUrlLoading(WebView view, WebResourceRequest request) {
            return !PAGE.equals(request.getUrl().toString());
        }

        /** Телефону не хватило памяти: прогресс уже на диске, поэтому просто открываем игру заново. */
        @Override
        public boolean onRenderProcessGone(WebView view, RenderProcessGoneDetail detail) {
            if (view != web) return true;
            close();
            long now = SystemClock.elapsedRealtime();
            if (crashed != 0 && now - crashed < 60000) finish();
            else open();
            crashed = now;
            return true;
        }
    }

    /** То, что игра может попросить у телефона. */
    private final class Bridge {
        @JavascriptInterface
        public String info() {
            ActivityManager.MemoryInfo memory = new ActivityManager.MemoryInfo();
            ((ActivityManager) getSystemService(ACTIVITY_SERVICE)).getMemoryInfo(memory);
            return "{\"memory\":" + memory.totalMem / 1048576 + ",\"cores\":" + Runtime.getRuntime().availableProcessors()
                    + ",\"language\":\"" + Locale.getDefault().getLanguage() + "\",\"insets\":[" + left + "," + top + "," + right + "," + bottom + "]}";
        }

        @JavascriptInterface
        public String list() { return disk.list(); }

        @JavascriptInterface
        public String read(String key) { return disk.read(key); }

        @JavascriptInterface
        public void write(String key, String text) { disk.write(key, text); }

        @JavascriptInterface
        public void remove(String key) { disk.remove(key); }

        /** Короткий отклик, который учитывает настройку телефона и не требует разрешений. */
        @JavascriptInterface
        public void haptic(int kind) {
            runOnUiThread(() -> { if (web != null) web.performHapticFeedback(kind); });
        }

        /** Узнаёт точное время у сервера. О самой игре и игроке ничего не передаётся. */
        @JavascriptInterface
        public void time(int id) {
            new Thread(() -> {
                int code = 0;
                long millis = 0;
                HttpURLConnection link = null;
                try {
                    link = (HttpURLConnection) new URL(CLOCK).openConnection();
                    link.setRequestMethod("HEAD");
                    link.setRequestProperty("User-Agent", "MonsterMart");
                    link.setConnectTimeout(6000);
                    link.setReadTimeout(6000);
                    link.setUseCaches(false);
                    link.setInstanceFollowRedirects(false);
                    code = link.getResponseCode();
                    millis = link.getDate();
                } catch (IOException | SecurityException noInternet) {
                    code = 0;
                } finally {
                    if (link != null) link.disconnect();
                }
                String answer = "time(" + id + "," + code + "," + millis / 1000 + ")";
                runOnUiThread(() -> tell(answer));
            }, "time").start();
        }

        @JavascriptInterface
        public int noticeState() { return GiftReminder.allowed(MainActivity.this) ? 2 : 1; }

        /** Спрашивает разрешение на уведомления. Вызывается, только когда игрок сам включил их в настройках игры. */
        @JavascriptInterface
        public void noticeAsk() { runOnUiThread(MainActivity.this::askForNotices); }

        @JavascriptInterface
        public void notice(int seconds, String title, String text) { GiftReminder.set(MainActivity.this, seconds, title, text); }

        /** Открывает системное окно «Поделиться» со снимком магазина. Кому его отправить, выбирает игрок; сама игра ничего не публикует. */
        @JavascriptInterface
        public boolean share(String picture, String text) {
            Uri photo;
            try {
                photo = PhotoProvider.save(MainActivity.this, Base64.decode(picture, Base64.DEFAULT));
            } catch (IOException | IllegalArgumentException noSpace) {
                return false;
            }
            Intent send = new Intent(Intent.ACTION_SEND).setType("image/jpeg").putExtra(Intent.EXTRA_STREAM, photo).putExtra(Intent.EXTRA_TEXT, text)
                    .addFlags(Intent.FLAG_GRANT_READ_URI_PERMISSION);
            send.setClipData(ClipData.newUri(getContentResolver(), getString(R.string.app_name), photo));
            runOnUiThread(() -> startActivity(Intent.createChooser(send, null)));
            return true;
        }

        @JavascriptInterface
        public void quit() {
            disk.flush();
            runOnUiThread(MainActivity.this::finishAndRemoveTask);
        }
    }

    // Напоминания о подарке -----------------------------------------------------------------

    private long asked;

    private void askForNotices() {
        if (GiftReminder.allowed(this)) return;
        if (Build.VERSION.SDK_INT >= 33 && checkSelfPermission(Manifest.permission.POST_NOTIFICATIONS) != PackageManager.PERMISSION_GRANTED) {
            asked = SystemClock.elapsedRealtime();
            requestPermissions(new String[] {Manifest.permission.POST_NOTIFICATIONS}, 1);
        } else openNoticeSettings();
    }

    @Override
    public void onRequestPermissionsResult(int request, String[] names, int[] results) {
        super.onRequestPermissionsResult(request, names, results);
        boolean refused = results.length > 0 && results[0] != PackageManager.PERMISSION_GRANTED;
        // Телефон ответил сразу, не показав вопрос: раньше уже отказали. Тогда открываем его настройки.
        if (refused && SystemClock.elapsedRealtime() - asked < 400) openNoticeSettings();
    }

    private void openNoticeSettings() {
        try {
            startActivity(new Intent(Settings.ACTION_APP_NOTIFICATION_SETTINGS).putExtra(Settings.EXTRA_APP_PACKAGE, getPackageName()));
        } catch (ActivityNotFoundException missing) {
            asked = 0;
        }
    }

    // Старый системный браузер --------------------------------------------------------------
    private int engineVersion() {
        // В этой сборке для разработчика страницу можно осмотреть с компьютера, в версии для игроков — нет.
        try {
            if ((getApplicationInfo().flags & ApplicationInfo.FLAG_DEBUGGABLE) != 0) WebView.setWebContentsDebuggingEnabled(true);
            Matcher found = Pattern.compile("Chrome/(\\d+)").matcher(WebSettings.getDefaultUserAgent(this));
            return found.find() ? Integer.parseInt(found.group(1)) : OLDEST_ENGINE;
        } catch (RuntimeException missing) {
            return 0;
        }
    }

    private void explain() {
        float unit = getResources().getDisplayMetrics().density;
        LinearLayout box = new LinearLayout(this);
        box.setOrientation(LinearLayout.VERTICAL);
        box.setGravity(Gravity.CENTER);
        int side = Math.round(28 * unit);
        box.setPadding(side, side, side, side);
        TextView text = new TextView(this);
        text.setText(R.string.old_engine);
        text.setTextColor(0xFFF8FAFC);
        text.setTextSize(18);
        text.setGravity(Gravity.CENTER);
        text.setPadding(0, 0, 0, side);
        Button update = new Button(this);
        update.setText(R.string.update);
        update.setOnClickListener(view -> {
            PackageInfo engine = WebView.getCurrentWebViewPackage();
            String name = engine != null ? engine.packageName : "com.google.android.webview";
            try {
                startActivity(new Intent(Intent.ACTION_VIEW, Uri.parse("market://details?id=" + name)));
            } catch (ActivityNotFoundException noStore) {
                update.setEnabled(false);
            }
        });
        box.addView(text);
        box.addView(update, new LinearLayout.LayoutParams(ViewGroup.LayoutParams.WRAP_CONTENT, ViewGroup.LayoutParams.WRAP_CONTENT));
        root.addView(box, new FrameLayout.LayoutParams(ViewGroup.LayoutParams.MATCH_PARENT, ViewGroup.LayoutParams.MATCH_PARENT));
    }
}
