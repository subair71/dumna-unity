#if UNITY_ANDROID
using System.IO;
using System.Xml.Linq;
using UnityEditor.Android;
using UnityEngine;
using UnityEditor.Build;

public sealed class AndroidDemo : IPostGenerateGradleAndroidProject
{
    [UnityEngine.Scripting.Preserve,System.Serializable] class Config{public Project project_info;public Client[] client;}
    [UnityEngine.Scripting.Preserve,System.Serializable] class Project{public string project_id,project_number,storage_bucket;}
    [UnityEngine.Scripting.Preserve,System.Serializable] class Client{public Info client_info;public Key[] api_key;}
    [UnityEngine.Scripting.Preserve,System.Serializable] class Info{public string mobilesdk_app_id;public App android_client_info;}
    [UnityEngine.Scripting.Preserve,System.Serializable] class App{public string package_name;}
    [UnityEngine.Scripting.Preserve,System.Serializable] class Key{public string current_key;}
    static void ServiceValues(string src){
        var strings=new XElement("resources");
        void Entry(string key,string value){
            if(!string.IsNullOrWhiteSpace(value))strings.Add(new XElement("string",new XAttribute("name",key),new XAttribute("translatable","false"),value));
        }
        string json=System.Environment.GetEnvironmentVariable("DUMNA_FIREBASE_JSON");
        if(string.IsNullOrEmpty(json)&&File.Exists("Native/google-services.json"))json=File.ReadAllText("Native/google-services.json");
        if(!string.IsNullOrEmpty(json)){
            var config=JsonUtility.FromJson<Config>(json);
            var selected=System.Array.Find(config.client,c=>c.client_info?.android_client_info?.package_name=="com.bilvok.dumna.shola");
            if(selected==null)throw new BuildFailedException("Dumna Android Firebase client is missing");
            Entry("google_app_id",selected.client_info.mobilesdk_app_id);
            Entry("google_api_key",selected.api_key[0].current_key);
            Entry("project_id",config.project_info.project_id);
            Entry("gcm_defaultSenderId",config.project_info.project_number);
            Entry("google_storage_bucket",config.project_info.storage_bucket);
        }
        if(UnityEditor.EditorUserBuildSettings.buildAppBundle){
            if(string.IsNullOrWhiteSpace(json))throw new BuildFailedException("Firebase client required for Play bundle");
            Entry("dumna_distribution","play");
        }else Entry("dumna_play_key",System.Environment.GetEnvironmentVariable("DUMNA_PLAY_PUBLIC_KEY"));
        var path=Path.Combine(src,"res","values");
        Directory.CreateDirectory(path);strings.Save(Path.Combine(path,"dumna_config.xml"));
    }
    public int callbackOrder => 450;
    public void OnPostGenerateGradleAndroidProject(string path)
    {
        string src=Path.Combine(path,"src","main");
        var dest=Path.Combine(src,"java","com","bilvok","dumna");
        Directory.CreateDirectory(dest);
        bool play=UnityEditor.EditorUserBuildSettings.buildAppBundle;
        File.Copy(Path.GetFullPath("Native/DumnaAds.java"),Path.Combine(dest,"DumnaAds.java"),true);
        string service=File.ReadAllText("Native/JungleServices.java");
        if(play)service=System.Text.RegularExpressions.Regex.Replace(service,@"(?s)// BEGIN_BILLING.*?// END_BILLING","");
        File.WriteAllText(Path.Combine(dest,"JungleServices.java"),service);
        ServiceValues(src);
        string gradle=Path.Combine(path,"build.gradle");
        if(!File.ReadAllText(gradle).Contains("com.google.android.gms:play-services-ads:"))
            File.AppendAllText(gradle,"\ndependencies { implementation 'com.google.android.gms:play-services-ads:24.9.0' }\n");
        if(!File.ReadAllText(gradle).Contains("com.google.android.ump:user-messaging-platform:"))
            File.AppendAllText(gradle,"\ndependencies { implementation 'com.google.android.ump:user-messaging-platform:4.0.0' }\n");
        if(!play)File.AppendAllText(gradle,"\ndependencies { implementation 'com.android.billingclient:billing:8.3.0' }\n");
        if(!File.ReadAllText(gradle).Contains("com.google.firebase:firebase-bom:"))
            File.AppendAllText(gradle,@"
dependencies {
    implementation platform('com.google.firebase:firebase-bom:34.6.0')
    implementation 'com.google.firebase:firebase-analytics'
    implementation 'com.google.firebase:firebase-auth'
    implementation 'com.google.firebase:firebase-firestore'
}
");
        string props=Path.Combine(path,"..","gradle.properties");
        File.AppendAllText(props,"\nandroid.useAndroidX=true\n");
        var manifest=Path.Combine(src,"AndroidManifest.xml");
        var doc=XDocument.Load(manifest);
        XNamespace android="http://schemas.android.com/apk/res/android";
        XNamespace tools="http://schemas.android.com/tools";
        var app=doc.Root.Element("application");
        if(app==null)throw new BuildFailedException("Missing Android application");
        foreach(string name in new[]{"firebase_analytics_collection_enabled","google_analytics_adid_collection_enabled","google_analytics_default_allow_ad_personalization_signals"})
            app.Add(new XElement("meta-data",new XAttribute(android+"name",name),new XAttribute(android+"value","false")));
        const string id="com.google.android.gms.ads.APPLICATION_ID";
        foreach(var e in app.Elements("meta-data"))
            if((string)e.Attribute(android+"name")==id){e.Remove();break;}
        app.Add(new XElement("meta-data",new XAttribute(android+"name",id),
            new XAttribute(android+"value",play ? "ca-app-pub-6783312363438752~8771464232" : "ca-app-pub-3940256099942544~3347511713")));
        if(doc.Root.GetNamespaceOfPrefix("tools")==null)doc.Root.SetAttributeValue(XNamespace.Xmlns+"tools",tools.NamespaceName);
        doc.Root.AddFirst(new XElement("uses-permission",new XAttribute(android+"name","com.google.android.gms.permission.AD_ID"),new XAttribute(tools+"node","remove")));
        doc.Save(manifest);
    }
}
#endif
