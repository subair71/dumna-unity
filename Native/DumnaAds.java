package com.bilvok.dumna;
import android.app.Activity;
import com.google.android.gms.ads.appopen.AppOpenAd;
import android.view.Gravity;
import android.view.ViewGroup;
import android.widget.FrameLayout;
import android.os.Bundle;
import android.os.SystemClock;
import com.google.android.gms.ads.*;
import com.google.android.gms.ads.interstitial.*;
import com.google.android.gms.ads.rewarded.*;
import com.google.ads.mediation.admob.AdMobAdapter;

// The Play bundle serves only the opt-in rescue placement. APKs use Google sample inventory.
public final class DumnaAds {
    private static final String TEST="ca-app-pub-3940256099942544/";
    private static final String EXTRA_LIFE = "ca-app-pub-6783312363438752/3757655751";
    private static boolean play, sdkReady, loadingReward;
    private static long retryRewardAt;
    private static volatile long rewardLoadedAt;
    private static AdView banner;
    private static volatile AppOpenAd welcome;
    private static volatile long loaded;
    public static void pulse(Activity a){
        a.runOnUiThread(()->a.getWindow().getDecorView().performHapticFeedback(android.view.HapticFeedbackConstants.VIRTUAL_KEY));
    }
    public static boolean readyOpen(){return welcome!=null&&android.os.SystemClock.elapsedRealtime()-loaded<14400000L;}
    public static void open(Activity a){
        result=0;
        a.runOnUiThread(()->{
            if(busy||!readyOpen()||a.isFinishing()||a.isDestroyed()){result=-1;return;}
            int seq=generation;
            busy=true;AppOpenAd ad=welcome;welcome=null;
            ad.setFullScreenContentCallback(new FullScreenContentCallback(){
                @Override public void onAdDismissedFullScreenContent(){finish(a, seq, 1);}
                @Override public void onAdFailedToShowFullScreenContent(AdError err){finish(a, seq, 1);}
            });
            ad.show(a);
        });
    }
    private static volatile InterstitialAd full;
    private static volatile RewardedAd reward;
    private static volatile int result;
    private static boolean busy, requested, initialized;
    private static int generation;
    private static void finish(Activity activity, int sequence, int outcome) {
        if (sequence != generation) return;
        busy = false;
        result = outcome;
        preload(activity, sequence);
    }
    private static AdRequest request(){
        Bundle extras=new Bundle();
        extras.putString("npa","1");
        return new AdRequest.Builder().addNetworkExtrasBundle(AdMobAdapter.class,extras).build();
    }
    public static void start(Activity a){
        a.runOnUiThread(()->{
            if(initialized)return;
            initialized=true;
            play=JungleServices.isPlay(a);
            int seq=++generation;
            MobileAds.initialize(a, status->a.runOnUiThread(()->{
                if(seq!=generation || a.isFinishing() || a.isDestroyed())return;
                sdkReady=true;
                MobileAds.setAppMuted(true);
                preload(a,seq);
                if(requested)banner(a,true);
            }));
        });
    }
    private static void preload(Activity a,int seq){
        if(!sdkReady||a.isFinishing()||a.isDestroyed()||seq!=generation)return;
        loadReward(a,seq);
        if(play)return;
        if(!readyOpen())AppOpenAd.load(a,TEST+"9257395921",request(),new AppOpenAd.AppOpenAdLoadCallback(){
            @Override public void onAdLoaded(AppOpenAd ad){
                if(seq==generation){loaded=android.os.SystemClock.elapsedRealtime();welcome=ad;}
            }
        });
        if(full==null)InterstitialAd.load(a,TEST+"1033173712",request(),new InterstitialAdLoadCallback(){
            @Override public void onAdLoaded(InterstitialAd ad){if(seq==generation)full=ad;}
        });
    }
    private static boolean hasReward(){
        return reward!=null && SystemClock.elapsedRealtime()-rewardLoadedAt<3600000L;
    }
    private static void loadReward(Activity a,int seq){
        if(seq!=generation || !sdkReady || loadingReward || hasReward() ||
                a.isFinishing() || a.isDestroyed() || SystemClock.elapsedRealtime()<retryRewardAt)return;
        loadingReward=true;
        reward=null;
        RewardedAd.load(a,play ? EXTRA_LIFE : TEST+"5224354917",request(),new RewardedAdLoadCallback(){
            @Override public void onAdLoaded(RewardedAd ad){
                if(seq!=generation)return;
                loadingReward=false;
                rewardLoadedAt=SystemClock.elapsedRealtime();
                reward=ad;
            }
            @Override public void onAdFailedToLoad(LoadAdError error){
                if(seq!=generation)return;
                loadingReward=false;
                retryRewardAt=SystemClock.elapsedRealtime()+30000L;
            }
        });
    }
    public static boolean rewardReady(Activity a){
        if(hasReward())return true;
        a.runOnUiThread(()->loadReward(a,generation));
        return false;
    }
    public static void banner(Activity a,boolean show){
        a.runOnUiThread(()->{
            requested=show;
            if(!show){
                if(banner!=null){
                    if(banner.getParent() instanceof ViewGroup)((ViewGroup)banner.getParent()).removeView(banner);
                    banner.destroy();banner=null;
                }
                return;
            }
            if(play||!initialized||banner!=null||a.isFinishing()||a.isDestroyed())return;
            banner=new AdView(a);
            banner.setAdUnitId(TEST+"6300978111");
            banner.setAdSize(AdSize.BANNER);
            a.addContentView(banner,new FrameLayout.LayoutParams(-2,-2,Gravity.CENTER_HORIZONTAL|Gravity.BOTTOM));
            banner.loadAd(request());
        });
    }
    public static boolean available(boolean bonus){return bonus?hasReward():full!=null;}
    public static int poll(){return result;}
    public static void show(Activity a,boolean bonus){
        result=0;
        a.runOnUiThread(()->{
            if(busy||!available(bonus)||a.isFinishing()||a.isDestroyed()){result=-1;return;}
            busy=true;
            final int seq=generation;
            final boolean[] earned={false};
            FullScreenContentCallback cb=new FullScreenContentCallback(){
                @Override public void onAdDismissedFullScreenContent(){finish(a, seq, earned[0] ? 2 : 1);}
                @Override public void onAdFailedToShowFullScreenContent(AdError error){finish(a, seq, -1);}
            };
            if(bonus){
                RewardedAd ad=reward;reward=null;ad.setFullScreenContentCallback(cb);
                ad.show(a,item->earned[0]=true);
            }else{
                InterstitialAd ad=full;full=null;ad.setFullScreenContentCallback(cb);ad.show(a);
            }
        });
    }
    public static void stop(Activity a){
        a.runOnUiThread(()->{generation++;initialized=false;sdkReady=false;loadingReward=false;
            busy=false;result=-1;retryRewardAt=0;
            banner(a,false);welcome=null;full=null;reward=null;});
    }
}
