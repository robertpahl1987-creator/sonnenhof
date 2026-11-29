package de.robert.updater;

import android.app.AlarmManager;
import android.app.Notification;
import android.app.NotificationChannel;
import android.app.NotificationManager;
import android.app.PendingIntent;
import android.content.BroadcastReceiver;
import android.content.Context;
import android.content.Intent;
import android.os.Build;

/** Erinnerungen von Sonnenhof (z. B. "Deine Felder sind reif"), auch wenn die App geschlossen ist. */
public class Notify extends BroadcastReceiver {
    static final String CHANNEL = "sonnenhof";

    static PendingIntent pending(Context ctx, int id, String title, String text) {
        Intent i = new Intent(ctx, Notify.class);
        i.putExtra("id", id);
        if (title != null) i.putExtra("title", title);
        if (text != null) i.putExtra("text", text);
        return PendingIntent.getBroadcast(ctx, id, i, PendingIntent.FLAG_UPDATE_CURRENT | PendingIntent.FLAG_IMMUTABLE);
    }

    public static void schedule(Context ctx, int id, long atMillis, String title, String text) {
        try {
            AlarmManager am = (AlarmManager) ctx.getSystemService(Context.ALARM_SERVICE);
            if (am != null) am.set(AlarmManager.RTC_WAKEUP, atMillis, pending(ctx, id, title, text));
        } catch (Exception e) { }
    }

    public static void cancel(Context ctx, int id) {
        try {
            AlarmManager am = (AlarmManager) ctx.getSystemService(Context.ALARM_SERVICE);
            if (am != null) am.cancel(pending(ctx, id, null, null));
            NotificationManager nm = (NotificationManager) ctx.getSystemService(Context.NOTIFICATION_SERVICE);
            if (nm != null) nm.cancel(id);
        } catch (Exception e) { }
    }

    @Override
    public void onReceive(Context ctx, Intent intent) {
        try {
            NotificationManager nm = (NotificationManager) ctx.getSystemService(Context.NOTIFICATION_SERVICE);
            if (nm == null) return;
            if (Build.VERSION.SDK_INT >= 26)
                nm.createNotificationChannel(new NotificationChannel(CHANNEL, "Sonnenhof", NotificationManager.IMPORTANCE_DEFAULT));
            Notification.Builder b = Build.VERSION.SDK_INT >= 26 ? new Notification.Builder(ctx, CHANNEL) : new Notification.Builder(ctx);
            b.setSmallIcon(ctx.getApplicationInfo().icon)
             .setContentTitle(intent.getStringExtra("title"))
             .setContentText(intent.getStringExtra("text"))
             .setAutoCancel(true);
            Intent open = ctx.getPackageManager().getLaunchIntentForPackage(ctx.getPackageName());
            if (open != null) b.setContentIntent(PendingIntent.getActivity(ctx, 0, open, PendingIntent.FLAG_UPDATE_CURRENT | PendingIntent.FLAG_IMMUTABLE));
            nm.notify(intent.getIntExtra("id", 0), b.build());
        } catch (Exception e) { }
    }
}
