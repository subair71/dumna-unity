#if UNITY_ANDROID
using System.IO;
using System.Xml.Linq;
using UnityEditor.Android;
using UnityEditor.Build;

public sealed class AndroidDemo : IPostGenerateGradleAndroidProject
{
    public int callbackOrder => 450;
    public void OnPostGenerateGradleAndroidProject(string path)
    {
        string src=Path.Combine(path,"src","main");
        var dest=Path.Combine(src,"java","com","bilvok","dumna");
        Directory.CreateDirectory(dest);
        File.Copy(Path.GetFullPath("Native/DumnaAds.java"),Path.Combine(dest,"DumnaAds.java"),true);
        string gradle=Path.Combine(path,"build.gradle");
        if(!File.ReadAllText(gradle).Contains("com.google.android.gms:play-services-ads:"))
            File.AppendAllText(gradle,"\ndependencies { implementation 'com.google.android.gms:play-services-ads:24.9.0' }\n");
        string props=Path.Combine(path,"..","gradle.properties");
        File.AppendAllText(props,"\nandroid.useAndroidX=true\n");
        var manifest=Path.Combine(src,"AndroidManifest.xml");
        var doc=XDocument.Load(manifest);
        XNamespace android="http://schemas.android.com/apk/res/android";
        XNamespace tools="http://schemas.android.com/tools";
        var app=doc.Root.Element("application");
        if(app==null)throw new BuildFailedException("Missing Android application");
        const string id="com.google.android.gms.ads.APPLICATION_ID";
        foreach(var e in app.Elements("meta-data"))
            if((string)e.Attribute(android+"name")==id){e.Remove();break;}
        app.Add(new XElement("meta-data",new XAttribute(android+"name",id),
            new XAttribute(android+"value","ca-app-pub-3940256099942544~3347511713")));
        if(doc.Root.GetNamespaceOfPrefix("tools")==null)doc.Root.SetAttributeValue(XNamespace.Xmlns+"tools",tools.NamespaceName);
        doc.Root.AddFirst(new XElement("uses-permission",new XAttribute(android+"name","com.google.android.gms.permission.AD_ID"),new XAttribute(tools+"node","remove")));
        doc.Save(manifest);
    }
}
#endif
