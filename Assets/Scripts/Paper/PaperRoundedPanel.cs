using UnityEngine;
using UnityEngine.UI;

// Signed-distance rounded panels, with a one-pixel coverage fringe even when rotated.
[ExecuteAlways,DisallowMultipleComponent,RequireComponent(typeof(Image))]
public sealed class PaperRoundedPanel : BaseMeshEffect, IMaterialModifier
{
    [SerializeField] private float radius=12;
    [SerializeField] private Color fill=Color.white;
    [SerializeField] private Texture2D paper;
    private Material roundedMaterial;
    private float lastScale;
    public void Configure(float cornerRadius,Color fillColour,Texture2D paperTexture=null)
    {
        radius=cornerRadius;fill=fillColour;paper=paperTexture;
        var image=GetComponent<Image>();image.sprite=null;image.type=Image.Type.Simple;image.color=Color.white;
        graphic.SetMaterialDirty();graphic.SetVerticesDirty();
    }
    public Material GetModifiedMaterial(Material source)
    {
        if(!IsActive())return source;
        var shader=Resources.Load<Shader>("Paper/PaperRounded");if(shader==null)return source;
        if(roundedMaterial==null)roundedMaterial=new Material(shader){hideFlags=HideFlags.HideAndDontSave};
        foreach(var key in new[]{"_StencilComp","_Stencil","_StencilOp","_StencilReadMask","_StencilWriteMask","_ColorMask"})
            if(source!=null&&source.HasProperty(key))roundedMaterial.SetFloat(key,source.GetFloat(key));
        if(source!=null&&source.IsKeywordEnabled("UNITY_UI_CLIP_RECT"))roundedMaterial.EnableKeyword("UNITY_UI_CLIP_RECT");else roundedMaterial.DisableKeyword("UNITY_UI_CLIP_RECT");
        var rect=((RectTransform)transform).rect;
        roundedMaterial.SetVector("_RectSize",new Vector4(rect.width,rect.height,0,0));roundedMaterial.SetFloat("_Radius",radius);roundedMaterial.SetColor("_Tint",fill);
        roundedMaterial.SetFloat("_UsePaper",paper==null?0:1);roundedMaterial.SetTexture("_PaperTex",paper==null?Texture2D.whiteTexture:paper);
        return roundedMaterial;
    }
    public override void ModifyMesh(VertexHelper mesh)
    {
        if(!IsActive())return;var rect=((RectTransform)transform).rect;if(rect.width<1||rect.height<1)return;
        float scale=graphic.canvas==null?1:graphic.canvas.scaleFactor;float pad=1.5f/Mathf.Max(.1f,scale);
        var vertex=UIVertex.simpleVert;
        for(int i=0;i<mesh.currentVertCount;i++)
        {
            mesh.PopulateUIVertex(ref vertex,i);
            float dx=(vertex.uv0.x-.5f)*2*pad,dy=(vertex.uv0.y-.5f)*2*pad;
            vertex.position+=new Vector3(dx,dy,0);vertex.uv0+=new Vector4(dx/rect.width,dy/rect.height,0,0);mesh.SetUIVertex(vertex,i);
        }
    }
    private void LateUpdate()
    {
        if(graphic==null||graphic.canvas==null)return;
        float scale=graphic.canvas.scaleFactor;if(!Mathf.Approximately(scale,lastScale)){lastScale=scale;graphic.SetVerticesDirty();graphic.SetMaterialDirty();}
    }
    protected override void OnRectTransformDimensionsChange(){base.OnRectTransformDimensionsChange();if(graphic!=null)graphic.SetMaterialDirty();}
    protected override void OnDestroy(){if(roundedMaterial!=null){if(Application.isPlaying)Destroy(roundedMaterial);else DestroyImmediate(roundedMaterial);}base.OnDestroy();}
}
