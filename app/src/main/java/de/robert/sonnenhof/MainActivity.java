package de.robert.sonnenhof;

import android.app.Activity;
import android.content.Intent;
import android.content.pm.PackageInfo;
import android.graphics.Color;
import android.graphics.drawable.GradientDrawable;
import android.net.Uri;
import android.os.Build;
import android.os.Bundle;
import android.provider.Settings;
import android.view.Gravity;
import android.view.View;
import android.webkit.WebSettings;
import android.webkit.WebView;
import android.webkit.WebViewClient;
import android.widget.FrameLayout;
import android.widget.LinearLayout;
import android.widget.ProgressBar;
import android.widget.TextView;
import android.content.res.ColorStateList;

import androidx.core.content.FileProvider;

import org.json.JSONArray;
import org.json.JSONObject;

import java.io.ByteArrayOutputStream;
import java.io.File;
import java.io.FileOutputStream;
import java.io.InputStream;
import java.net.HttpURLConnection;
import java.net.URL;

public class MainActivity extends Activity {
    private static final String REPO = "https://api.github.com/repos/robertpahl1987-creator/sonnenhof/releases";

    private WebView web;
    private LinearLayout bar;
    private TextView label;
    private ProgressBar prog;
    private File readyApk;
    private boolean waitingForPermission;
    private boolean isTest;

    @Override
    protected void onCreate(Bundle state) {
        super.onCreate(state);
        FrameLayout root = new FrameLayout(this);

        web = new WebView(this);
        WebSettings s = web.getSettings();
        s.setJavaScriptEnabled(true);
        s.setDomStorageEnabled(true);   // Spielstand (localStorage)
        s.setDatabaseEnabled(true);
        web.setWebViewClient(new WebViewClient());
        web.setOverScrollMode(WebView.OVER_SCROLL_NEVER);
        root.addView(web, new FrameLayout.LayoutParams(-1, -1));

        // Update-Leiste mit Fortschrittsbalken
        bar = new LinearLayout(this);
        bar.setOrientation(LinearLayout.VERTICAL);
        int p = dp(14);
        bar.setPadding(p, dp(10), p, dp(12));
        GradientDrawable bg = new GradientDrawable();
        bg.setColor(Color.parseColor("#33270F"));
        bg.setCornerRadius(dp(16));
        bar.setBackground(bg);
        bar.setElevation(dp(8));
        label = new TextView(this);
        label.setTextColor(Color.WHITE);
        label.setTextSize(15);
        bar.addView(label);
        prog = new ProgressBar(this, null, android.R.attr.progressBarStyleHorizontal);
        prog.setMax(100);
        prog.setProgressTintList(ColorStateList.valueOf(Color.parseColor("#FFC42E")));
        prog.setProgressBackgroundTintList(ColorStateList.valueOf(Color.parseColor("#6B5A3A")));
        LinearLayout.LayoutParams pl = new LinearLayout.LayoutParams(-1, dp(14));
        pl.topMargin = dp(8);
        bar.addView(prog, pl);
        bar.setVisibility(View.GONE);
        bar.setOnClickListener(v -> { if (readyApk != null) install(readyApk); });
        FrameLayout.LayoutParams bl = new FrameLayout.LayoutParams(-1, -2, Gravity.TOP);
        bl.setMargins(dp(12), dp(64), dp(12), 0);
        root.addView(bar, bl);

        // Testversion: kleines Schild unten links
        isTest = "test".equals(getString(R.string.update_channel));
        if (isTest) {
            TextView tag = new TextView(this);
            String ver = "";
            try { ver = getPackageManager().getPackageInfo(getPackageName(), 0).versionName; } catch (Exception ignored) { }
            tag.setText(ver.isEmpty() ? "TEST" : ver.toUpperCase());
            tag.setTextColor(Color.WHITE);
            tag.setTextSize(11);
            tag.setPadding(dp(8), dp(3), dp(8), dp(3));
            GradientDrawable tb = new GradientDrawable();
            tb.setColor(Color.parseColor("#FF8A3D"));
            tb.setCornerRadius(dp(10));
            tag.setBackground(tb);
            tag.setElevation(dp(6));
            FrameLayout.LayoutParams tl = new FrameLayout.LayoutParams(-2, -2, Gravity.BOTTOM | Gravity.START);
            tl.setMargins(dp(8), 0, 0, dp(70));
            root.addView(tag, tl);
        }

        setContentView(root);
        if (state != null) web.restoreState(state);
        else web.loadUrl("file:///android_asset/index.html");

        checkForUpdate();
    }

    private int dp(int v) { return Math.round(v * getResources().getDisplayMetrics().density); }

    private long currentVersion() {
        try {
            PackageInfo pi = getPackageManager().getPackageInfo(getPackageName(), 0);
            return Build.VERSION.SDK_INT >= 28 ? pi.getLongVersionCode() : pi.versionCode;
        } catch (Exception e) { return Long.MAX_VALUE; }
    }

    private void show(String text, int percent, boolean indeterminate) {
        runOnUiThread(() -> {
            bar.setVisibility(View.VISIBLE);
            label.setText(text);
            prog.setIndeterminate(indeterminate);
            prog.setProgress(percent);
        });
    }

    private void hide() { runOnUiThread(() -> bar.setVisibility(View.GONE)); }

    private void checkForUpdate() {
        new Thread(() -> {
            try {
                // Testversion: neueste Vorab-Version (test-N); offizielle App: neueste freigegebene Version
                HttpURLConnection c = (HttpURLConnection) new URL(isTest ? REPO + "?per_page=20" : REPO + "/latest").openConnection();
                c.setRequestProperty("Accept", "application/vnd.github+json");
                c.setConnectTimeout(8000);
                c.setReadTimeout(8000);
                if (c.getResponseCode() != 200) return;
                String body = readAll(c.getInputStream());
                JSONObject rel = null;
                if (isTest) {
                    JSONArray all = new JSONArray(body);
                    long best = -1;
                    for (int i = 0; i < all.length(); i++) {
                        JSONObject r = all.getJSONObject(i);
                        String t = r.getString("tag_name");
                        if (!t.startsWith("test-")) continue;
                        long n = Long.parseLong(t.replaceAll("\\D", ""));
                        if (n > best) { best = n; rel = r; }
                    }
                    if (rel == null) return;
                } else {
                    rel = new JSONObject(body);
                    if (!rel.getString("tag_name").startsWith("v")) return;
                }
                String digits = rel.getString("tag_name").replaceAll("\\D", "");
                if (digits.isEmpty() || Long.parseLong(digits) <= currentVersion()) return;
                String what = isTest ? "Neue Testversion " + digits : "Neue Version 1." + digits;

                String url = null;
                JSONArray assets = rel.getJSONArray("assets");
                for (int i = 0; i < assets.length(); i++) {
                    JSONObject a = assets.getJSONObject(i);
                    if (a.getString("name").endsWith(".apk")) { url = a.getString("browser_download_url"); break; }
                }
                if (url == null) return;

                show(what + " wird geladen … 0 %", 0, true);
                File dir = new File(getCacheDir(), "updates");
                dir.mkdirs();
                File apk = new File(dir, "Sonnenhof-update.apk");

                HttpURLConnection d = (HttpURLConnection) new URL(url).openConnection();
                d.setInstanceFollowRedirects(true);
                d.setConnectTimeout(15000);
                d.setReadTimeout(30000);
                long total = d.getContentLengthLong();
                try (InputStream in = d.getInputStream(); FileOutputStream out = new FileOutputStream(apk)) {
                    byte[] buf = new byte[32 * 1024];
                    long done = 0;
                    int n, last = -1;
                    while ((n = in.read(buf)) > 0) {
                        out.write(buf, 0, n);
                        done += n;
                        if (total > 0) {
                            int pct = (int) (done * 100 / total);
                            if (pct != last) {
                                last = pct;
                                show(what + " wird geladen … " + pct + " %", pct, false);
                            }
                        }
                    }
                }
                readyApk = apk;
                show("Update geladen – tippe hier zum Installieren", 100, false);
                runOnUiThread(() -> install(apk));
            } catch (Exception e) {
                hide();
            }
        }).start();
    }

    private void install(File apk) {
        if (Build.VERSION.SDK_INT >= 26 && !getPackageManager().canRequestPackageInstalls()) {
            waitingForPermission = true;
            show("Bitte „Aus dieser Quelle installieren“ erlauben und zurückkehren", 100, false);
            startActivity(new Intent(Settings.ACTION_MANAGE_UNKNOWN_APP_SOURCES,
                    Uri.parse("package:" + getPackageName())));
            return;
        }
        Uri uri = FileProvider.getUriForFile(this, getPackageName() + ".files", apk);
        Intent i = new Intent(Intent.ACTION_VIEW);
        i.setDataAndType(uri, "application/vnd.android.package-archive");
        i.addFlags(Intent.FLAG_GRANT_READ_URI_PERMISSION | Intent.FLAG_ACTIVITY_NEW_TASK);
        startActivity(i);
    }

    private static String readAll(InputStream in) throws Exception {
        ByteArrayOutputStream b = new ByteArrayOutputStream();
        byte[] buf = new byte[8192];
        int n;
        while ((n = in.read(buf)) > 0) b.write(buf, 0, n);
        in.close();
        return b.toString("UTF-8");
    }

    @Override protected void onSaveInstanceState(Bundle out) { super.onSaveInstanceState(out); web.saveState(out); }
    @Override protected void onPause() { super.onPause(); web.onPause(); }

    @Override
    protected void onResume() {
        super.onResume();
        web.onResume();
        if (waitingForPermission && readyApk != null && (Build.VERSION.SDK_INT < 26 || getPackageManager().canRequestPackageInstalls())) {
            waitingForPermission = false;
            install(readyApk);
        }
    }
}
