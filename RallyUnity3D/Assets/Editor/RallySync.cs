#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using Process = System.Diagnostics.Process;
using ProcessStartInfo = System.Diagnostics.ProcessStartInfo;

namespace Rally.EditorTools
{
    // Started only through the menu, with a review step before any code is replaced.
    // No background polling, credentials, server, arbitrary URLs or project uploads.
    public static class RallySync
    {
        const string Menu="Tools/一拍即合/同步更新";
        const string Repo="z1092634546/terrapulse", Branch="rally-unity-3d";
        const string First="8fd55a90d58e3bbb8d5433a9e7e39ad15ffd03f9";
        const string Stamp="UserSettings/RallyClubVersion.txt";
        const string Bundle="Assets/Editor/RallyFirstUpdate.bytes";
        const string Prefix="RallyUnity3D/";
        const string Title="一拍即合 · 同步更新";
        static bool busy;
        static string Root => Path.GetDirectoryName(Application.dataPath);
        static string Local(string name) => Path.Combine(Root,name);
        static bool Ready => !EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isCompiling;
        static bool IsHash(string s) => Regex.IsMatch(s??"", @"\A[0-9a-f]{40}\z");
        static void Require(bool condition,string why)
        {
            if(!condition)throw new InvalidOperationException(why);
        }

        [MenuItem(Menu,false,21)]
        static async void Sync()
        {
            if(busy)return;
            if(!Ready){EditorUtility.DisplayDialog(Title,"请先停止 Play 并等待编译完成。","知道了");return;}
            busy=true;
            try{
                Require(File.Exists(Local("Assets/Rally3D/Resources/Rally3D/SportPark.fbx")) &&
                        File.Exists(Local("Assets/Scripts/RallyWorld.cs")),
                        "请在 RallyUnity3D 三维工程中使用这个菜单。");
                EditorUtility.DisplayProgressBar(Title,"正在检查工程版本…",.1f);
                bool git=false;
                for(var d=new DirectoryInfo(Root);d!=null;d=d.Parent)
                    if(Directory.Exists(Path.Combine(d.FullName,".git")) ||
                       File.Exists(Path.Combine(d.FullName,".git"))){git=true;break;}
                bool updated=git?await GitUpdate():await ArchiveUpdate();
                EditorUtility.ClearProgressBar();
                if(updated){
                    AssetDatabase.Refresh();
                    EditorUtility.DisplayDialog(Title,"同步完成。等待编译结束后，打开 Tools → 一拍即合 → 画面调节。","完成");
                }
            }catch(Exception ex){
                EditorUtility.ClearProgressBar();
                EditorUtility.DisplayDialog(Title,"同步未完成。"+ex.Message,"关闭");
            }finally{
                EditorUtility.ClearProgressBar();
                busy=false;
            }
        }
        static bool Approve(string commit,IEnumerable<string> files,string detail)
        {
            EditorUtility.ClearProgressBar();
            var list=files.ToArray();
            if(list.Length==0){
                EditorUtility.DisplayDialog(Title,"当前工程已是此版本。","完成");
                return false;
            }
            string summary=string.Join("\n",list.Take(12))+(list.Length>12?"\n…":"");
            return EditorUtility.DisplayDialog(Title,
                Repo+"  /  "+Branch+"  ·  "+commit.Substring(0,8)+"\n\n"+summary+
                "\n\n"+detail+"\nUnity 将编译并运行更新的代码。仅在信任来源时继续。","应用更新","取消");
        }

        // A real checkout stays a checkout. Never reset, stash or switch the user's branch.
        static async Task<string> Git(string args)
        {
            var start=new ProcessStartInfo("git",args){
                WorkingDirectory=Root,UseShellExecute=false,RedirectStandardOutput=true,
                RedirectStandardError=true,CreateNoWindow=true
            };
            start.EnvironmentVariables["GIT_TERMINAL_PROMPT"]="0";
            using(var p=Process.Start(start)){
                var output=p.StandardOutput.ReadToEndAsync();
                var errors=p.StandardError.ReadToEndAsync();
                if(!await Task.Run(()=>p.WaitForExit(60000))){
                    p.Kill();
                    throw new TimeoutException("Git 连接超时，请检查网络。");
                }
                string info=await errors;
                Require(p.ExitCode==0,"Git 操作已停止。"+info);
                return (await output).Trim();
            }
        }
        static async Task CheckCheckout()
        {
            Require(await Git("rev-parse --abbrev-ref HEAD")==Branch,
                    "当前 Git 分支不匹配。请在 GitHub Desktop 中选择 "+Branch+"。");
            string url=await Git("remote get-url origin");
            Require(url=="https://github.com/"+Repo+".git"||url=="https://github.com/"+Repo||
                    url=="git@github.com:"+Repo+".git","当前工程的 Git 仓库与一拍即合不一致。");
            Require(await Git("status --porcelain --untracked-files=no")=="",
                    "检测到本地改动。请先在 GitHub Desktop 中检查和保存改动。");
        }
        static async Task<bool> GitUpdate()
        {
            await CheckCheckout();
            string before=await Git("rev-parse HEAD");
            await Git("fetch --no-tags origin refs/heads/"+Branch);
            string rev=await Git("rev-parse FETCH_HEAD");
            Require(IsHash(rev),"Git 未返回有效版本号。");
            string diff=await Git("diff --name-only HEAD "+rev);
            if(!Approve(rev,diff.Split(new[]{'\n'},StringSplitOptions.RemoveEmptyEntries),
                        "将快进更新当前 Git 工程。"))return false;
            await CheckCheckout();
            Require(Ready && before==await Git("rev-parse HEAD"),"工程已变化，请重新同步。");
            await Git("merge --ff-only "+rev);
            return true;
        }

        // ZIP projects have no .git. Compare Git blobs with the last accepted version
        // and only patch the game code. Models, scenes, .meta files and saves are excluded.
        [Serializable] internal class Tree {
            public string sha="";
            public bool truncated=false;
            public Entry[] tree=null;
        }
        [Serializable] internal class Entry {
            public string path="",sha="",type="",mode="";
            public string previous="",data="";
            public string FileName => path.Substring(Prefix.Length);
        }
        static readonly Regex Source=new Regex(@"\ARallyUnity3D/Assets/((Scripts|Editor)/[a-zA-Z0-9_]+\.cs|Resources/[a-zA-Z0-9_]+\.(shader|cginc))\z");
        internal static Entry[] Sources(Tree t)
        {
            Require(t!=null && IsHash(t.sha) && !t.truncated && t.tree!=null,"工程目录不完整，请重试。");
            var items=t.tree.Where(e=>e.type=="blob" && e.mode=="100644" && Source.IsMatch(e.path)
                && !e.path.EndsWith("/RallySync.cs",StringComparison.OrdinalIgnoreCase)).ToArray();
            Require(items.Length>0 && items.Length<150 && items.All(e=>IsHash(e.sha)) &&
                items.Select(e=>e.path).Distinct(StringComparer.OrdinalIgnoreCase).Count()==items.Length,
                "文件清单有误，同步已取消。");
            return items;
        }
        internal static string Blob(byte[] data)
        {
            using(var sha=SHA1.Create()){
                var header=Encoding.ASCII.GetBytes("blob "+data.Length+"\0");
                sha.TransformBlock(header,0,header.Length,header,0);
                sha.TransformFinalBlock(data,0,data.Length);
                return BitConverter.ToString(sha.Hash).Replace("-","").ToLowerInvariant();
            }
        }
        static string ReadHash(string name)
        {
            string f=Root;
            foreach(string part in name.Split('/')){
                f=Path.Combine(f,part);
                if(Directory.Exists(f)||File.Exists(f))
                    Require((File.GetAttributes(f)&FileAttributes.ReparsePoint)==0,"跳过符号链接 "+name);
            }
            return File.Exists(f)?Blob(File.ReadAllBytes(f)):"";
        }
        internal static bool NeedsUpdate(string name,string local,string previous,string next)
        {
            if(local==next || previous==next)return false;
            Require(local==previous,"本地文件有改动或版本不同，已停止以保留你的修改。\n"+name);
            return true;
        }
        static async Task<Tree> FetchTree(HttpClient client,string version)
        {
            var json=await client.GetStringAsync("https://api.github.com/repos/"+Repo+
                "/git/trees/"+version+"?recursive=1");
            return JsonUtility.FromJson<Tree>(json);
        }
        static async Task<bool> ArchiveUpdate()
        {
            var last=File.Exists(Local(Stamp))?File.ReadAllText(Local(Stamp)).Trim():First;
            Require(IsHash(last),"找不到同步版本记录。");
            bool offline=last==First && File.Exists(Local(Bundle)) && !File.Exists(Local("Assets/Scripts/CourtLook.cs"));
            using(var handler=new HttpClientHandler{AllowAutoRedirect=false})
            using(var http=new HttpClient(handler)){
                http.DefaultRequestHeaders.UserAgent.ParseAdd("RallyClub-Unity/1.0");
                http.Timeout=TimeSpan.FromSeconds(25);
                http.MaxResponseContentBufferSize=2*1024*1024;
                var head=offline?JsonUtility.FromJson<Tree>(File.ReadAllText(Local(Bundle))):await FetchTree(http,Branch);
                var candidates=Sources(head).Where(e=>ReadHash(e.FileName)!=e.sha).ToList();
                if(candidates.Count>0&&!offline){
                    var old=Sources(await FetchTree(http,last)).ToDictionary(e=>e.path,e=>e.sha);
                    foreach(var e in candidates)e.previous=old.TryGetValue(e.path,out var hash)?hash:"";
                }
                var changes=candidates.Where(e=>NeedsUpdate(e.FileName,ReadHash(e.FileName),e.previous,e.sha)).ToList();
                if(changes.Count==0){
                    if(candidates.Count==0){
                        Directory.CreateDirectory(Local("UserSettings"));
                        File.WriteAllText(Local(Stamp),head.sha);
                    }
                    EditorUtility.ClearProgressBar();
                    EditorUtility.DisplayDialog(Title,"没有待更新的脚本或着色器。","完成");
                    return false;
                }
                if(!Approve(head.sha,changes.Select(e=>e.FileName),
                    (offline?"本次使用内附的离线更新。":"将下载以上文件。")+"原文件会备份到 UserSettings/RallyBackups。"))return false;
                var staged=new Dictionary<string,byte[]>();
                foreach(var e in changes){
                    EditorUtility.DisplayProgressBar(Title,"正在校验 "+e.FileName,(float)staged.Count/changes.Count);
                    var bytes=offline?Convert.FromBase64String(e.data):
                        await http.GetByteArrayAsync("https://raw.githubusercontent.com/"+Repo+"/"+head.sha+"/"+e.path);
                    Require(Blob(bytes)==e.sha,"文件校验失败。"+e.FileName);
                    staged.Add(e.FileName,bytes);
                }
                Require(Ready,"请在停止播放并等待编译后再试。");
                foreach(var e in changes)Require(ReadHash(e.FileName)==e.previous,"下载时文件已改变。"+e.FileName);
                Install(staged,head.sha);
                return true;
            }
        }
        internal static void Install(Dictionary<string,byte[]> changes,string revision)
        {
            var folder=Local("UserSettings/RallyBackups/"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff"));
            Directory.CreateDirectory(folder);
            var written=new List<string>();
            changes.Add(Stamp,Encoding.ASCII.GetBytes(revision));
            foreach(string name in changes.Keys){
                if(!File.Exists(Local(name)))continue;
                string copy=Path.Combine(folder,name);
                Directory.CreateDirectory(Path.GetDirectoryName(copy));
                File.Copy(Local(name),copy);
            }
            AssetDatabase.StartAssetEditing();
            try{
                foreach(var p in changes){
                    string target=Local(p.Key);
                    Directory.CreateDirectory(Path.GetDirectoryName(target));
                    written.Add(p.Key);
                    File.WriteAllBytes(target,p.Value);
                }
            }catch{
                foreach(string name in written){
                    string copy=Path.Combine(folder,name);
                    if(File.Exists(copy))File.Copy(copy,Local(name),true);
                    else File.Delete(Local(name));
                }
                throw;
            }finally{AssetDatabase.StopAssetEditing();}
        }
    }
}
#endif
