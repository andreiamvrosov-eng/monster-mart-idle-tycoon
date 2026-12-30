package com.novagames.monstermart;

import android.content.Context;
import android.util.Log;

import java.io.ByteArrayOutputStream;
import java.io.File;
import java.io.FileInputStream;
import java.io.FileOutputStream;
import java.io.IOException;
import java.io.InputStream;
import java.nio.charset.StandardCharsets;
import java.util.concurrent.ExecutorService;
import java.util.concurrent.Executors;
import java.util.concurrent.TimeUnit;

/**
 * Файлы игры на телефоне. Новая запись сначала целиком ложится во временный файл и только потом заменяет прежнюю,
 * поэтому выключение телефона посреди сохранения не портит прогресс. Папка та же, что у версии, собранной в Unity.
 */
final class Disk {
    private static final String FILE = "file:", FRESH = ".new";
    private final File saves, own;
    private final ExecutorService queue = Executors.newSingleThreadExecutor();

    Disk(Context context) {
        File shared = context.getExternalFilesDir(null);
        own = context.getFilesDir();
        saves = shared != null ? shared : own;
    }

    /** Имена всех записей, по одному в строке. */
    String list() {
        StringBuilder names = new StringBuilder();
        collect(new File(saves, "saves"), FILE + "saves", names);
        if (new File(own, "prefs.txt").isFile()) names.append("prefs\n");
        return names.toString();
    }

    private static void collect(File folder, String name, StringBuilder names) {
        File[] all = folder.listFiles();
        if (all == null) return;
        for (File f : all) {
            if (f.isDirectory()) collect(f, name + "/" + f.getName(), names);
            else if (!f.getName().endsWith(FRESH)) names.append(name).append('/').append(f.getName()).append('\n');
        }
    }

    String read(String key) {
        File file = find(key);
        if (file == null || !file.isFile()) return null;
        try (InputStream in = new FileInputStream(file)) {
            ByteArrayOutputStream all = new ByteArrayOutputStream();
            byte[] part = new byte[16384];
            for (int n; (n = in.read(part)) > 0; ) all.write(part, 0, n);
            return new String(all.toByteArray(), StandardCharsets.UTF_8);
        } catch (IOException e) {
            Log.w("MonsterMart", "Не прочитан файл " + file.getName(), e);
            return null;
        }
    }

    void write(String key, String text) {
        final File file = find(key);
        if (file == null) return;
        final byte[] data = text.getBytes(StandardCharsets.UTF_8);
        queue.execute(() -> replace(file, data));
    }

    void remove(String key) {
        final File file = find(key);
        if (file != null) queue.execute(file::delete);
    }

    private static void replace(File file, byte[] data) {
        File folder = file.getParentFile(), fresh = new File(folder, file.getName() + FRESH);
        if (!folder.isDirectory() && !folder.mkdirs()) Log.w("MonsterMart", "Не создана папка " + folder);
        try (FileOutputStream out = new FileOutputStream(fresh)) {
            out.write(data);
            out.getFD().sync();
        } catch (IOException e) {
            Log.w("MonsterMart", "Не записан файл " + file.getName(), e);
            return;
        }
        if (!fresh.renameTo(file)) Log.w("MonsterMart", "Не заменён файл " + file.getName());
    }

    /** Ждёт, пока все записи окажутся на диске. */
    void flush() {
        try {
            queue.submit(() -> { }).get(3, TimeUnit.SECONDS);
        } catch (Exception e) {
            Log.w("MonsterMart", "Запись на диск затянулась", e);
        }
    }

    /** Файл по имени записи. Имя может указывать только внутрь папок игры. */
    private File find(String key) {
        if ("prefs".equals(key)) return new File(own, "prefs.txt");
        if (!key.startsWith(FILE + "saves/")) return null;
        String path = key.substring(FILE.length());
        for (String part : path.split("/", -1)) if (!part.matches("[A-Za-z0-9_-][A-Za-z0-9._-]*")) return null;
        return new File(saves, path);
    }
}
