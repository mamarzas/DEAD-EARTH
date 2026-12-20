package com.mamarzas.deadearth.field;

import android.app.Activity;
import android.graphics.Color;
import android.media.AudioAttributes;
import android.media.AudioFocusRequest;
import android.media.AudioManager;
import android.net.Uri;
import android.os.Bundle;
import android.view.View;
import android.view.WindowManager;
import android.webkit.WebResourceRequest;
import android.webkit.WebResourceResponse;
import android.webkit.WebSettings;
import android.webkit.WebView;
import android.webkit.WebViewClient;
import java.io.ByteArrayInputStream;
import java.io.IOException;
import java.util.Collections;

// Offline test host for the alternate Three.js field edition. This is not a Unity activity.
public final class FieldActivity extends Activity {
    private WebView player;
    private AudioManager audio;
    private AudioFocusRequest focus;
    private boolean foreground;
    private static final String ORIGIN="https://appassets.androidplatform.net/";

    @Override protected void onCreate(Bundle state) {
        super.onCreate(state);
        getWindow().addFlags(WindowManager.LayoutParams.FLAG_KEEP_SCREEN_ON);
        audio = getSystemService(AudioManager.class);
        focus = new AudioFocusRequest.Builder(AudioManager.AUDIOFOCUS_GAIN)
            .setAudioAttributes(new AudioAttributes.Builder().setUsage(AudioAttributes.USAGE_GAME)
                .setContentType(AudioAttributes.CONTENT_TYPE_MUSIC).build())
            .setOnAudioFocusChangeListener(this::audioChanged).build();
        player = new WebView(this);
        player.setBackgroundColor(Color.rgb(8,13,17));
        WebSettings settings=player.getSettings();
        settings.setJavaScriptEnabled(true);
        settings.setDomStorageEnabled(true);
        settings.setMediaPlaybackRequiresUserGesture(false);
        settings.setAllowContentAccess(false);
        settings.setAllowFileAccess(false);
        settings.setBlockNetworkLoads(true);
        settings.setMixedContentMode(WebSettings.MIXED_CONTENT_NEVER_ALLOW);
        player.setWebViewClient(new LocalFiles());
        setContentView(player);
        player.loadUrl(ORIGIN+"index.html");
    }

    private static String mime(String path) {
        if(path.endsWith(".html")) return "text/html";
        if(path.endsWith(".json")) return "application/json";
        if(path.endsWith(".ogg")) return "audio/ogg";
        if(path.endsWith(".jpg")) return "image/jpeg";
        if(path.endsWith(".png")) return "image/png";
        if(path.endsWith(".glb")) return "model/gltf-binary";
        return "application/octet-stream";
    }

    private final class LocalFiles extends WebViewClient {
        @Override public WebResourceResponse shouldInterceptRequest(WebView view,WebResourceRequest request){
            Uri uri=request.getUrl();
            String path=uri.getPath();
            if("https".equals(uri.getScheme()) && "appassets.androidplatform.net".equals(uri.getAuthority())
                && path!=null && !path.contains("..") && (path.equals("/index.html") || path.startsWith("/game/"))){
                try {
                    return new WebResourceResponse(mime(path),path.endsWith("html")||path.endsWith("json")?"UTF-8":null,
                        getAssets().open(path.substring(1)));
                } catch(IOException missing) { /* return an explicit local 404 below */ }
            }
            return new WebResourceResponse("text/plain","UTF-8",404,"Not Found",Collections.emptyMap(),new ByteArrayInputStream(new byte[0]));
        }
        @Override public boolean shouldOverrideUrlLoading(WebView view,WebResourceRequest request){
            if("deadearth://exit".equals(request.getUrl().toString()))finish();
            return true;
        }
    }

    private void audioChanged(int status) {
        if (player==null || !foreground) return;
        if(status==AudioManager.AUDIOFOCUS_GAIN)player.evaluateJavascript("window.dispatchEvent(new Event('field-focus'))",null);
        else suspend();
    }
    private void suspend(){player.evaluateJavascript("window.dispatchEvent(new Event('field-blur'))",null);}

    @Override public void onWindowFocusChanged(boolean visible) {
        super.onWindowFocusChanged(visible);
        if(visible)getWindow().getDecorView().setSystemUiVisibility(View.SYSTEM_UI_FLAG_LAYOUT_STABLE|
            View.SYSTEM_UI_FLAG_FULLSCREEN|View.SYSTEM_UI_FLAG_HIDE_NAVIGATION|View.SYSTEM_UI_FLAG_IMMERSIVE_STICKY);
    }
    @Override public void onBackPressed(){player.evaluateJavascript("window.nativeBack && window.nativeBack()",null);}
    @Override protected void onPause(){
        foreground=false;
        suspend();player.onPause();audio.abandonAudioFocusRequest(focus);
        super.onPause();
    }
    @Override protected void onResume(){
        super.onResume();
        player.onResume();foreground=true;
        if(audio.requestAudioFocus(focus)==AudioManager.AUDIOFOCUS_REQUEST_GRANTED)audioChanged(AudioManager.AUDIOFOCUS_GAIN);
    }
    @Override protected void onDestroy(){
        if(player!=null){player.stopLoading();player.destroy();player=null;}
        super.onDestroy();
    }
}