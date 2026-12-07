using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Explicit scene installation, never an automatic post-import operation.</summary>
public static class PaperGameInstaller
{
    private const string ScenePath = "Assets/Scenes/GridPractice.unity";
    [MenuItem("Bean Escape/Install paper presentation")]
    public static void Install()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play Mode before installing.");
        if (SceneManager.GetActiveScene().path != ScenePath)
        {
            if (SceneManager.GetActiveScene().isDirty) throw new InvalidOperationException("An unrelated scene has unsaved changes.");
            EditorSceneManager.OpenScene(ScenePath);
        }
        if (UnityEngine.Object.FindAnyObjectByType<PaperGameSession>() != null)
            throw new InvalidOperationException("Paper presentation already installed; refusing to duplicate it.");
        BakeSprites();
        if(Resources.Load<Font>("Paper/PaperNotoSansSC")==null) throw new InvalidOperationException("Missing bundled Noto Sans SC font.");
        var player=UnityEngine.Object.FindAnyObjectByType<PlayerGridMovement>();
        var snake=UnityEngine.Object.FindAnyObjectByType<Snake>();
        var food=UnityEngine.Object.FindAnyObjectByType<Food>();
        var obstacle=UnityEngine.Object.FindAnyObjectByType<Obstacle>();
        if(player==null||snake==null||food==null||obstacle==null)throw new InvalidOperationException("Expected the existing four gameplay components.");
        Undo.RecordObject(player,"Set agreed sprint multiplier");
        var serialized=new SerializedObject(player);serialized.FindProperty("speedMultiplier").floatValue=2f;serialized.ApplyModifiedProperties();
        var go=new GameObject("PaperGame");Undo.RegisterCreatedObjectUndo(go,"Install paper presentation");
        var session=go.AddComponent<PaperGameSession>();var audio=go.AddComponent<PaperAudio>();var view=go.AddComponent<PaperGameView>();
        view.player=player;view.snake=snake;view.food=food;view.obstacle=obstacle;view.session=session;view.audioPlayer=audio;
        view.BuildCanvas(Camera.main);
        Canvas.ForceUpdateCanvases();EditorUtility.SetDirty(view);EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        // The original linked-list and prefab initialization must precede food candidate selection.
        var snakeScript=MonoScript.FromMonoBehaviour(snake);MonoImporter.SetExecutionOrder(snakeScript,-40);
        var scenes=EditorBuildSettings.scenes.ToList();int index=scenes.FindIndex(s=>s.path==ScenePath);
        if(index<0)scenes.Add(new EditorBuildSettingsScene(ScenePath,true));else scenes[index]=new EditorBuildSettingsScene(ScenePath,true);
        EditorBuildSettings.scenes=scenes.ToArray();
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());AssetDatabase.SaveAssets();
        Selection.activeGameObject=go;
        Debug.Log("PAPER_INSTALL_OK: native UI, paper actors, sampled SFX; existing BFS retained.");
    }
    private static void BakeSprites()
    {
        const string folder="Assets/Resources/Paper/Art";Directory.CreateDirectory(folder);
        foreach(string kind in new[]{"Paper","Snake","Bean","Star","Rock","Dot"})
        {
            int size=kind=="Paper"?256:128;var texture=new Texture2D(size,size,TextureFormat.RGBA32,false);
            var pixels=new Color[size*size];var random=new System.Random(317+kind.Length);
            for(int y=0;y<size;y++)for(int x=0;x<size;x++)
            {
                float px=(x+.5f)/size*2-1,py=(y+.5f)/size*2-1,r=Mathf.Sqrt(px*px+py*py);
                float edge=0;Color color=Color.white;
                if(kind=="Paper") {float ax=Mathf.Abs(px),ay=Mathf.Abs(py);edge=(ax<.93f||ay<.93f||new Vector2(ax-.93f,ay-.93f).magnitude<.07f)?1:0;color=new Color(1,.983f,.936f);}
                if(kind=="Dot")edge=Mathf.Clamp01((.95f-r)*30);
                if(kind=="Snake"){edge=Mathf.Clamp01((.95f-r)*30);color=r>.82f?new Color(1,.99f,.94f):new Color(.54f,.66f,.31f);}
                if(kind=="Bean") {float q=Mathf.Sqrt(Mathf.Pow((px+.06f*Mathf.Sin(py*3))/.91f,2)+Mathf.Pow(py/.70f,2));edge=Mathf.Clamp01((1-q)*25);color=q>.87f?new Color(1,.99f,.94f):new Color(.39f,.74f,.79f);}
                if(kind=="Star") {float angle=Mathf.Atan2(py,px)-Mathf.PI/2;float local=Mathf.Repeat(angle+Mathf.PI/5,Mathf.PI*2/5)-Mathf.PI/5;float radius=.91f*(.55f+.45f*(Mathf.Abs(local)/(Mathf.PI/5)));edge=Mathf.Clamp01((radius-r)*28);color=r>radius-.11f?new Color(1,.99f,.94f):new Color(.93f,.75f,.35f);}
                if(kind=="Rock") {float angle=Mathf.Atan2(py,px);float radius=.84f+.06f*Mathf.Cos(angle*5);edge=Mathf.Clamp01((radius-r)*25);color=r>radius-.11f?new Color(1,.99f,.94f):px+py>.1f?new Color(.75f,.70f,.62f):new Color(.61f,.57f,.50f);}
                float grain=(float)random.NextDouble()*.04f-.02f;color.r+=grain;color.g+=grain;color.b+=grain;color.a=edge;pixels[y*size+x]=color;
            }
            texture.SetPixels(pixels);texture.Apply();string path=folder+"/"+kind+".png";File.WriteAllBytes(path,texture.EncodeToPNG());UnityEngine.Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path);var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.alphaIsTransparency=true;importer.mipmapEnabled=false;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.filterMode=FilterMode.Bilinear;importer.SaveAndReimport();
        }
        foreach(string path in Directory.GetFiles("Assets/Resources/Paper/Audio/Source","*.wav"))
        {
            AssetDatabase.ImportAsset(path);var importer=(AudioImporter)AssetImporter.GetAtPath(path);importer.forceToMono=true;var settings=importer.defaultSampleSettings;settings.loadType=AudioClipLoadType.DecompressOnLoad;settings.compressionFormat=AudioCompressionFormat.PCM;importer.defaultSampleSettings=settings;importer.SaveAndReimport();
        }
    }
}

