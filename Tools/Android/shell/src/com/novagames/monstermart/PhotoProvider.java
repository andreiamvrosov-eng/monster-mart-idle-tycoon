package com.novagames.monstermart;

import android.content.ContentProvider;
import android.content.ContentValues;
import android.content.Context;
import android.database.Cursor;
import android.database.MatrixCursor;
import android.net.Uri;
import android.os.ParcelFileDescriptor;
import android.provider.OpenableColumns;

import java.io.File;
import java.io.FileNotFoundException;
import java.io.FileOutputStream;
import java.io.IOException;
import java.text.SimpleDateFormat;
import java.util.Date;
import java.util.Locale;

/**
 * Снимок магазина для другого приложения. Прочитать его может только то приложение, которое игрок сам выбрал
 * в окне «Поделиться», и только этот один файл. Доступ к галерее и контактам для этого не нужен.
 */
public final class PhotoProvider extends ContentProvider {
    private static final long DAY = 24L * 60 * 60 * 1000;

    private static File folder(Context context) { return new File(context.getCacheDir(), "photos"); }

    /** Кладёт снимок во временную папку игры и возвращает его адрес. Вчерашние снимки удаляются. */
    static Uri save(Context context, byte[] picture) throws IOException {
        // Снимок в формате JPEG всегда начинается с этих двух байтов. Пустым или испорченным делиться нечем.
        if (picture.length < 4 || (picture[0] & 0xFF) != 0xFF || (picture[1] & 0xFF) != 0xD8) throw new IOException("not a photo");
        File folder = folder(context);
        if (!folder.isDirectory() && !folder.mkdirs()) throw new IOException("no folder");
        long now = System.currentTimeMillis();
        File[] files = folder.listFiles();
        if (files != null) for (File old : files) if (now - old.lastModified() > DAY && !old.delete()) old.deleteOnExit();
        String name = "MonsterMart-" + new SimpleDateFormat("yyyyMMdd-HHmmss", Locale.ROOT).format(new Date(now)) + ".jpg";
        try (FileOutputStream out = new FileOutputStream(new File(folder, name))) {
            out.write(picture);
        }
        return new Uri.Builder().scheme("content").authority(context.getPackageName() + ".photos").appendPath(name).build();
    }

    private File find(Uri uri) throws FileNotFoundException {
        String name = uri.getLastPathSegment();
        if (name == null || !name.matches("MonsterMart-[0-9-]+\\.jpg")) throw new FileNotFoundException("no such photo");
        File file = new File(folder(getContext()), name);
        if (!file.isFile()) throw new FileNotFoundException(name);
        return file;
    }

    @Override
    public boolean onCreate() { return true; }

    @Override
    public String getType(Uri uri) { return "image/jpeg"; }

    @Override
    public ParcelFileDescriptor openFile(Uri uri, String mode) throws FileNotFoundException {
        if (!"r".equals(mode)) throw new FileNotFoundException("read only");
        return ParcelFileDescriptor.open(find(uri), ParcelFileDescriptor.MODE_READ_ONLY);
    }

    @Override
    public Cursor query(Uri uri, String[] columns, String where, String[] values, String order) {
        String[] wanted = columns != null ? columns : new String[] {OpenableColumns.DISPLAY_NAME, OpenableColumns.SIZE};
        MatrixCursor answer = new MatrixCursor(wanted, 1);
        try {
            File file = find(uri);
            Object[] row = new Object[wanted.length];
            for (int i = 0; i < wanted.length; i++) {
                if (OpenableColumns.DISPLAY_NAME.equals(wanted[i])) row[i] = file.getName();
                else if (OpenableColumns.SIZE.equals(wanted[i])) row[i] = file.length();
            }
            answer.addRow(row);
        } catch (FileNotFoundException gone) {
            return answer;
        }
        return answer;
    }

    @Override
    public Uri insert(Uri uri, ContentValues values) { return null; }

    @Override
    public int delete(Uri uri, String where, String[] values) { return 0; }

    @Override
    public int update(Uri uri, ContentValues values, String where, String[] more) { return 0; }
}
