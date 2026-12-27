using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public class OverlapSmoke
{
    [Test]
    public void BuildScenesResolveInJamOrder()
    {
        var scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).ToArray();
        CollectionAssert.AreEqual(new[]
        {
            "Assets/Scenes/Opening Screen.unity",
            "Assets/Scenes/Tutorial.unity",
            "Assets/Scenes/Game.unity",
            "Assets/Scenes/End screen.unity"
        }, scenes.Select(scene => scene.path));

        foreach (var scene in scenes)
        {
            Assert.That(AssetDatabase.LoadAssetAtPath<SceneAsset>(scene.path), Is.Not.Null, scene.path);
            Assert.That(AssetDatabase.AssetPathToGUID(scene.path), Is.EqualTo(scene.guid.ToString()), scene.path);
        }
    }

    [Test]
    public void GameHasBothRoleBindings()
    {
        var game = EditorSceneManager.OpenPreviewScene("Assets/Scenes/Game.unity");
        try
        {
            // Game scripts live in Assembly-CSharp. Inspect the serialized links
            // without moving them into a new assembly or entering Play Mode.
            var manager = game.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<MonoBehaviour>(true))
                .Single(component => component && component.GetType().Name == "PlayersManager");
            var bindings = new SerializedObject(manager);
            AssertRole(bindings, "player1", "FrogPlayer");
            AssertRole(bindings, "player2", "Player2");
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(game);
        }
    }

    private static void AssertRole(SerializedObject bindings, string field, string script)
    {
        var actor = bindings.FindProperty(field)?.objectReferenceValue as GameObject;
        Assert.That(actor, Is.Not.Null, field);
        Assert.That(actor.GetComponent(script), Is.Not.Null, script);
    }
}
