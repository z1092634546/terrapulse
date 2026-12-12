using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace Rally
{
    public sealed partial class RallyGame
    {
        CourtMovie movie;
        RallyAudioTap tap;
        Texture2D capture;
        float started,clipNoticeUntil;
        string clipNotice,clipFile;
        bool Recording => movie!=null;
        int Milliseconds => Mathf.RoundToInt((Time.realtimeSinceStartup-started)*1000);
        string Elapsed => $"{Milliseconds/60000:00}:{Milliseconds/1000%60:00}";
        void Notice(string message)
        {
            clipNotice=message;clipNoticeUntil=Time.realtimeSinceStartup+4;
        }
        string ClipFolder()
        {
            string folder=Application.persistentDataPath;
            #if UNITY_EDITOR_OSX || UNITY_STANDALONE_OSX
            folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),"Movies");
            #endif
            return Path.Combine(folder,"RallyClub");
        }
        void ToggleClip()
        {
            if(Recording){StopClip();return;}
            if(Application.platform==RuntimePlatform.WebGLPlayer){
                Notice("请使用浏览器版录屏或系统录屏");return;
            }
            try{
                Directory.CreateDirectory(ClipFolder());
                clipFile=Path.Combine(ClipFolder(),DateTime.Now.ToString("'Rally-'yyyyMMdd-HHmmss-fff")+".mov");
                if(tap==null)tap=lens.gameObject.AddComponent<RallyAudioTap>();
                capture=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
                int hz=AudioSettings.outputSampleRate;
                var stream=new FileStream(clipFile,FileMode.CreateNew,FileAccess.Write,FileShare.Read);
                try{movie=new CourtMovie(stream,capture.width,capture.height,hz<=65535?hz:0);}
                catch{stream.Dispose();throw;}
                started=Time.realtimeSinceStartup;
                tap.StartMix();
                StartCoroutine(CaptureGame(movie));
            }
            catch(Exception error){ClipError(error);}
        }
        IEnumerator CaptureGame(CourtMovie output)
        {
            var frame=new WaitForEndOfFrame();
            int next=0;
            while(movie==output){
                yield return frame;
                if(movie!=output)yield break;
                if(Screen.width!=capture.width || Screen.height!=capture.height || output.Full){
                    StopClip();yield break;
                }
                int time=Milliseconds;
                if(time<next)continue;
                try{
                    tap.Drain(output);
                    capture.ReadPixels(new Rect(0,0,capture.width,capture.height),0,0,false);
                    output.Picture(capture.EncodeToJPG(77),time);
                    next=time+66;
                }
                catch(Exception error){ClipError(error);}
            }
        }
        void StopClip()
        {
            if(!Recording)return;
            try{
                if(movie.Frames==0){Notice("未录到画面，请再试一次");return;}
                tap.Drain(movie,true);
                movie.Finish(Milliseconds);
                #if UNITY_EDITOR_OSX || UNITY_STANDALONE_OSX
                Notice("录屏已保存至「影片 / RallyClub」");
                #else
                Notice("录屏已保存至游戏数据目录的 RallyClub 文件夹");
                #endif
                Debug.Log("录屏已保存 "+clipFile);
            }
            catch(Exception error){ClipError(error);}
            finally{ReleaseClip();}
        }
        void ReleaseClip()
        {
            if(tap!=null)tap.Drain(null,true);
            if(capture!=null)Destroy(capture);
            var output=movie; movie=null;
            if(output==null)return;
            try{
                output.Dispose();
                if(output.Frames==0)File.Delete(clipFile);
            }
            catch(IOException error){Debug.LogWarning(error.Message); Notice("无法保存录屏，请检查磁盘空间");}
        }
        void ClipError(Exception error)
        {
            Debug.LogWarning(error.Message);
            ReleaseClip();
            Notice("录屏失败，请检查存储权限或空间");
        }
        void OnDestroy()
        {
            StopClip();
            ReleaseSwatches();
            model.Dispose();
            partnerFigure.Dispose();
        }
    }
}
