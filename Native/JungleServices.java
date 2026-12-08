package com.bilvok.dumna;

import android.app.Activity;
import android.os.Bundle;
import android.util.Base64;
import com.google.firebase.FirebaseApp;
import com.google.firebase.analytics.FirebaseAnalytics;
import com.google.firebase.auth.FirebaseAuth;
import com.google.firebase.firestore.*;
// BEGIN_BILLING
import com.android.billingclient.api.*;
// END_BILLING
import java.util.*;
import java.security.*;
import java.security.spec.X509EncodedKeySpec;
import java.util.concurrent.ConcurrentHashMap;
import java.util.concurrent.ConcurrentLinkedQueue;
import org.json.JSONObject;

public final class JungleServices {
    private static volatile FirebaseAnalytics analytics;
    private static volatile boolean optIn;
    private static FirebaseAuth auth;
    private static FirebaseFirestore db;
// BEGIN_BILLING
    private static BillingClient billing;
    private static String publicKey="";
    private static final String[] ids={"dumna_remove_ads","dumna_starter"};
    private static final Map<String,ProductDetails> products=new ConcurrentHashMap<>();
// END_BILLING
    private static final ConcurrentLinkedQueue<String> queue=new ConcurrentLinkedQueue<>();
// BEGIN_BILLING
    private static final Set<String> checking=Collections.synchronizedSet(new HashSet<>());
// END_BILLING
    private static String value(Activity a,String key){
        int id=a.getResources().getIdentifier(key,"string",a.getPackageName());
        return id==0?"":a.getString(id);
    }
    public static boolean isPlay(Activity a){return "play".equals(value(a,"dumna_distribution"));}
    private static volatile boolean removing;
    public static void removeGuest(){
        if(removing)return;
        auth=FirebaseAuth.getInstance();
        com.google.firebase.auth.FirebaseUser guest=auth.getCurrentUser();
        if(guest==null){queue.offer("removed");return;}
        removing=true;
        String uid=guest.getUid();
        db=FirebaseFirestore.getInstance();
        WriteBatch batch=db.batch();
        batch.delete(db.collection("runners").document(uid.substring(0,10).toUpperCase(Locale.US)));
        batch.delete(db.collection("claims").document(uid));
        batch.commit().continueWithTask(done->{
            if(!done.isSuccessful())throw new IllegalStateException("Profile deletion failed");
            return guest.delete();
        }).addOnCompleteListener(task->{
            removing=false;
            if(task.isSuccessful()){queue.clear();queue.offer("removed");}
            else error("Retry online or use Privacy for help");
        });
    }
    public static int start(Activity a,boolean consent){
        int flags=0;
// BEGIN_BILLING
        publicKey=value(a,"dumna_play_key");
        flags=publicKey.isEmpty()?0:2;
// END_BILLING
        if(!value(a,"google_app_id").isEmpty()){
            if(FirebaseApp.initializeApp(a)!=null){
                analytics=FirebaseAnalytics.getInstance(a);consent(consent);
                flags|=1;
            }
        }
// BEGIN_BILLING
        if((flags&2)!=0)a.runOnUiThread(()->connect(a));
// END_BILLING
        return flags;
    }
    public static void consent(boolean on){
        optIn=on;if(analytics!=null)analytics.setAnalyticsCollectionEnabled(on);
    }
    public static void event(String name,int amount){
        if(!optIn||analytics==null)return;
        Bundle b=new Bundle();b.putLong("amount",amount);analytics.logEvent(name,b);
    }
    public static String poll(){String s=queue.poll();return s==null?"":s;}
    private static void error(String s){queue.offer("msg:"+s);}
// BEGIN_BILLING
    private static void connect(Activity a){
        if(billing!=null&&billing.isReady()){restore();return;}
        billing=BillingClient.newBuilder(a.getApplicationContext())
            .setListener((result,items)->{
                if(result.getResponseCode()==BillingClient.BillingResponseCode.OK&&items!=null){
                    for(Purchase p:items)verify(p);
                }else if(result.getResponseCode()==BillingClient.BillingResponseCode.ITEM_ALREADY_OWNED)restore();
                else error("Purchase cancelled or unavailable");
            })
            .enablePendingPurchases(PendingPurchasesParams.newBuilder().enableOneTimeProducts().build())
            .enableAutoServiceReconnection().build();
        billing.startConnection(new BillingClientStateListener(){
            public void onBillingServiceDisconnected(){error("Play disconnected");}
            public void onBillingSetupFinished(BillingResult result){
                if(result.getResponseCode()!=BillingClient.BillingResponseCode.OK){error("Play Store unavailable");return;}
                List<QueryProductDetailsParams.Product> list=new ArrayList<>();
                for(String id:ids)list.add(QueryProductDetailsParams.Product.newBuilder().setProductId(id).setProductType(BillingClient.ProductType.INAPP).build());
                billing.queryProductDetailsAsync(QueryProductDetailsParams.newBuilder().setProductList(list).build(),(status,details)->{
                    if(status.getResponseCode()!=BillingClient.BillingResponseCode.OK){error("Products unavailable");return;}
                    for(ProductDetails p:details.getProductDetailsList()){
                        ProductDetails.OneTimePurchaseOfferDetails offer=p.getOneTimePurchaseOfferDetails();
                        if(offer==null)continue;
                        products.put(p.getProductId(),p);
                        queue.offer("price:"+p.getProductId()+":"+offer.getFormattedPrice());
                    }
                });
                restore();
            }
        });
    }
    public static void restore(){
        if(billing==null||!billing.isReady()){error("Store not connected");return;}
        billing.queryPurchasesAsync(QueryPurchasesParams.newBuilder().setProductType(BillingClient.ProductType.INAPP).build(),(result,list)->{
            if(result.getResponseCode()==BillingClient.BillingResponseCode.OK){
                for(Purchase p:list)verify(p);
                if(list.isEmpty())error("No active purchases");
            }
        });
    }
    public static void buy(Activity a,int index){
        a.runOnUiThread(()->{
            if(billing==null||!billing.isReady()||!products.containsKey(ids[index])){error("Product not available");return;}
            ProductDetails p=products.get(ids[index]);
            BillingFlowParams.ProductDetailsParams.Builder item=BillingFlowParams.ProductDetailsParams.newBuilder().setProductDetails(p);
            String token=p.getOneTimePurchaseOfferDetails().getOfferToken();
            if(token!=null&&!token.isEmpty())item.setOfferToken(token);
            BillingFlowParams flow=BillingFlowParams.newBuilder().setProductDetailsParamsList(Collections.singletonList(item.build())).build();
            if(billing.launchBillingFlow(a,flow).getResponseCode()!=BillingClient.BillingResponseCode.OK)error("Cannot open Google Play");
        });
    }
    private static void verify(Purchase p){
        if(p.getPurchaseState()!=Purchase.PurchaseState.PURCHASED){error("Purchase pending");return;}
        try{
            if(!"com.bilvok.dumna.shola".equals(new JSONObject(p.getOriginalJson()).getString("packageName")))return;
            Signature sig=Signature.getInstance("SHA1withRSA");
            sig.initVerify(KeyFactory.getInstance("RSA").generatePublic(new X509EncodedKeySpec(Base64.decode(publicKey,Base64.DEFAULT))));
            sig.update(p.getOriginalJson().getBytes("UTF-8"));
            if(!sig.verify(Base64.decode(p.getSignature(),Base64.DEFAULT))){error("Verification failed");return;}
        }catch(Exception ignored){error("Verification failed");return;}
        for(String id:p.getProducts())if(Arrays.asList(ids).contains(id)){
            queue.offer("owned:"+id);
            if(!p.isAcknowledged()&&checking.add(p.getPurchaseToken())){
                billing.acknowledgePurchase(AcknowledgePurchaseParams.newBuilder().setPurchaseToken(p.getPurchaseToken()).build(),r->{
                    checking.remove(p.getPurchaseToken());
                    if(r.getResponseCode()!=BillingClient.BillingResponseCode.OK)error("Restore to retry confirmation");
                });
            }
        }
    }

// END_BILLING
    public static void stop(){
        // BEGIN_BILLING
        if(billing!=null){billing.endConnection();billing=null;}products.clear();
        // END_BILLING
    }
    // Public scores are pseudonymous. No email, contacts or advertising identifiers.
    public static void rank(int best,String invite){
        if(removing){error("Deleting profile");return;}
        if(analytics==null){error("Firebase is not configured");return;}
        auth=FirebaseAuth.getInstance();db=FirebaseFirestore.getInstance();
        if(auth.getCurrentUser()!=null){post(best,invite);return;}
        auth.signInAnonymously().addOnSuccessListener(result->post(best,invite)).addOnFailureListener(e->error("Anonymous sign-in unavailable"));
    }
    private static void post(int score,String invite){
        String uid=auth.getCurrentUser().getUid();
        String me=uid.substring(0,10).toUpperCase(Locale.US);
        if(me.equals(invite)){error("Use another player's code");return;}
        DocumentReference profile=db.collection("runners").document(me);
        DocumentReference claim=db.collection("claims").document(uid);
        db.runTransaction(tx->{
            DocumentSnapshot self=tx.get(profile);
            boolean exists=self.exists();
            long high=exists?self.getLong("best"):0L;
            long gifts=exists?self.getLong("gifts"):0L;
            if(!invite.isEmpty()){
                if(!exists||high<100||tx.get(claim).exists())return -1L;
                DocumentReference ref=db.collection("runners").document(invite);
                DocumentSnapshot friend=tx.get(ref);
                if(!friend.exists()||friend.getLong("best")<100)return -2L;
                tx.set(claim,Collections.singletonMap("inviter",invite));
                tx.update(ref,"gifts",friend.getLong("gifts")+1L);
                gifts++;
            }
            Map<String,Object> record=new HashMap<>();
            record.put("best",Math.max(high,(long)score));record.put("gifts",gifts);
            record.put("uid",uid);
            tx.set(profile,record);return gifts;
        }).addOnSuccessListener(count->{
            if(count<0){error(count==-1?"Already invited or run 100 m first":"Friend code unavailable");return;}
            queue.offer("code:"+me+":"+count);
            db.collection("runners").orderBy("best",Query.Direction.DESCENDING).limit(10).get()
              .addOnSuccessListener(rows->{
                  StringBuilder top=new StringBuilder("top:");
                  for(DocumentSnapshot row:rows)top.append(row.getId()).append("   ").append(row.getLong("best")).append(" m|");
                  queue.offer(top.toString());
              }).addOnFailureListener(e->error("Rankings unavailable"));
        }).addOnFailureListener(e->error("Check connection and ranking setup"));
    }
}
