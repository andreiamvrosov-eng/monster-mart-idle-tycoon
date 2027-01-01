package com.novagames.monstermart;

import android.app.AlarmManager;
import android.app.Notification;
import android.app.NotificationChannel;
import android.app.NotificationManager;
import android.app.PendingIntent;
import android.content.BroadcastReceiver;
import android.content.Context;
import android.content.Intent;

/** Напоминание о готовом подарке: телефон показывает его сам в назначенное время, сервер не нужен. */
public final class GiftReminder extends BroadcastReceiver {
    private static final String CHANNEL = "gift", TITLE = "title", TEXT = "text";

    static boolean allowed(Context context) { return manager(context).areNotificationsEnabled(); }

    /** Напомнить через столько секунд. Ноль отменяет напоминание и убирает показанное. */
    static void set(Context context, int seconds, String title, String text) {
        AlarmManager alarms = (AlarmManager) context.getSystemService(Context.ALARM_SERVICE);
        Intent intent = new Intent(context, GiftReminder.class).putExtra(TITLE, title).putExtra(TEXT, text);
        PendingIntent action = PendingIntent.getBroadcast(context, 1, intent, PendingIntent.FLAG_UPDATE_CURRENT | PendingIntent.FLAG_IMMUTABLE);
        if (seconds > 0) alarms.set(AlarmManager.RTC_WAKEUP, System.currentTimeMillis() + seconds * 1000L, action);
        else {
            alarms.cancel(action);
            manager(context).cancel(1);
        }
    }

    @Override
    public void onReceive(Context context, Intent intent) {
        String title = intent.getStringExtra(TITLE);
        if (title == null || !allowed(context)) return;
        NotificationManager manager = manager(context);
        manager.createNotificationChannel(new NotificationChannel(CHANNEL, context.getString(R.string.gift_channel), NotificationManager.IMPORTANCE_DEFAULT));
        Intent open = new Intent(context, MainActivity.class).addFlags(Intent.FLAG_ACTIVITY_NEW_TASK);
        manager.notify(1, new Notification.Builder(context, CHANNEL)
                .setSmallIcon(R.drawable.gift)
                .setColor(0xFF8B5CF6)
                .setContentTitle(title)
                .setContentText(intent.getStringExtra(TEXT))
                .setContentIntent(PendingIntent.getActivity(context, 2, open, PendingIntent.FLAG_UPDATE_CURRENT | PendingIntent.FLAG_IMMUTABLE))
                .setAutoCancel(true)
                .build());
    }

    private static NotificationManager manager(Context context) { return (NotificationManager) context.getSystemService(Context.NOTIFICATION_SERVICE); }
}
