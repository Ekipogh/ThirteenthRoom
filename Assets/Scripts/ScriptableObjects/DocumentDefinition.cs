using UnityEngine;

[CreateAssetMenu(fileName = "New Document Definition", menuName = "Scriptable Objects/DocumentDefinition")]
public class DocumentDefinition : ItemDefinition
{
    [SerializeField] private string documentTitle;
    [SerializeField, TextArea(5, 10)] private string documentContent;
    [SerializeField] private Sprite documentImage;

    public string DocumentTitle => documentTitle;
    public string DocumentContent => documentContent;
    public Sprite DocumentImage => documentImage;
}