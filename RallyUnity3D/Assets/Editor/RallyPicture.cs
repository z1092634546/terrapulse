using UnityEditor;
using UnityEngine;

namespace Rally.EditorTools
{
    public sealed class RallyPicture : EditorWindow
    {
        [MenuItem("Tools/一拍即合/画面调节",false,10)]
        static void Open()
        {
            var w=GetWindow<RallyPicture>("球场画面");
            w.minSize=new Vector2(345,355);
            w.Show();
        }

        void OnGUI()
        {
            RallyGame game=RallyGame.Current;
            var look=game?game.Look:CourtLook.Read();
            GUILayout.Space(8);
            EditorGUILayout.LabelField("一拍即合  /  球场画面",EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(game && game.ViewingCourt?
                "预览 Game 视图。拖动滑杆即生效，退出播放后保留。":
                "点击「预览双打」查看定格画面。设置会保存在本机。",
                MessageType.Info);
            if(!EditorApplication.isPlayingOrWillChangePlaymode || (game && game.InLobby)){
                if(GUILayout.Button("预览双打  ▶",GUILayout.Height(32))){
                    if(game)game.PreviewPoster();
                    else{
                        // Open the actual entry scene, respecting any unsaved changes.
                        if(UnityEngine.SceneManagement.SceneManager.GetActiveScene().path!="Assets/Scenes/Court.unity"){
                            if(!UnityEditor.SceneManagement.EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
                            UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/Court.unity");
                        }
                        SessionState.SetBool(RallyGame.PreviewKey,true);
                        EditorApplication.isPlaying=true;
                    }
                    return;
                }
            }
            if(game && game.IsPosterPreview)
                EditorGUILayout.LabelField("双打预览已定格。按空格开始比赛，Esc 返回大厅。",EditorStyles.wordWrappedLabel);
            GUILayout.Space(6);
            EditorGUI.BeginChangeCheck();
            look.baseline=GUILayout.Toolbar(look.baseline?1:0,new[]{"2.5D  ·  纸上球场","底线  ·  完整公园"})==1;
            GUILayout.Space(10);
            look.exposure=EditorGUILayout.Slider("曝光 EV",look.exposure,-1.5f,.5f);
            look.shade=EditorGUILayout.Slider("明暗层次",look.shade,0,1);
            look.ink=EditorGUILayout.Slider("描边粗细",look.ink,0,1.8f);
            look.print=EditorGUILayout.Slider("印刷纹理",look.print,0,1);
            bool changed=EditorGUI.EndChangeCheck();
            GUILayout.Space(10);
            if(GUILayout.Button("恢复复古预设",GUILayout.Height(28))){
                look=CourtLook.Poster;
                changed=true;
            }
            if(changed){
                if(game)game.ApplyLook(look);
                else look.Save();
            }
            GUILayout.Space(8);
            EditorGUILayout.LabelField("画面偏亮时，可以把曝光调到 −0.3 EV。",EditorStyles.wordWrappedLabel);
        }
        void OnFocus(){RallyGame.PreviewingLook=true;}
        void OnLostFocus(){RallyGame.PreviewingLook=false;}
        void OnDisable(){RallyGame.PreviewingLook=false;}
        void OnInspectorUpdate(){Repaint();}
    }
}
