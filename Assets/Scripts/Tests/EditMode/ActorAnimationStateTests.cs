using System.Linq;
using System.Reflection;
using DarkFlare;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace DarkFlare.Tests
{
    public class ActorAnimationStateTests
    {
        const string PlayerControllerPath = "Assets/Art/Animations/Controllers/Player.controller";
        const string MonsterControllerPath = "Assets/Art/Animations/Controllers/Monster_Basic.controller";
        const string PlayerPrefabPath = "Assets/Prefabs/Combat/Player.prefab";
        const string MonsterPrefabPath = "Assets/Prefabs/Combat/Monster_Basic.prefab";

        static readonly string[] RightFacingSourcePrefabPaths =
        {
            PlayerPrefabPath,
            "Assets/Prefabs/Combat/Monster_Swift.prefab",
            "Assets/Prefabs/Combat/Monster_Heavy.prefab",
        };

        [TestCase(PlayerControllerPath)]
        [TestCase(MonsterControllerPath)]
        public void AnimatorController_ContainsReachableCombatStates(string path)
        {
            AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);

            Assert.IsNotNull(controller, path);
            AssertParameter(controller, "Moving", AnimatorControllerParameterType.Bool);
            AssertParameter(controller, "Attack", AnimatorControllerParameterType.Trigger);
            AssertParameter(controller, "Hit", AnimatorControllerParameterType.Trigger);
            AssertParameter(controller, "Death", AnimatorControllerParameterType.Trigger);

            AnimatorStateMachine stateMachine = controller.layers[0].stateMachine;
            AnimatorState attack = GetState(stateMachine, "Attack");
            AnimatorState hit = GetState(stateMachine, "Hit");
            AnimatorState death = GetState(stateMachine, "Death");

            AssertAnyStateTransition(stateMachine, attack, "Attack");
            AssertAnyStateTransition(stateMachine, hit, "Hit");
            AssertAnyStateTransition(stateMachine, death, "Death");
            AssertLocomotionReturns(attack);
            AssertLocomotionReturns(hit);
            Assert.GreaterOrEqual(((AnimationClip)attack.motion).length, 0.3f);
            Assert.GreaterOrEqual(((AnimationClip)hit.motion).length, 0.2f);
            Assert.GreaterOrEqual(((AnimationClip)death.motion).length, 0.6f);
        }

        [Test]
        public void DirectionalFrames_PreservePhaseAcrossTurnsAndKeepIdleFacing()
        {
            var projection = new IsometricProjection(2f, 1f);
            for (int i = 0; i < 8; i++)
            {
                float angle = i * Mathf.PI / 4f;
                var input = new Vector2(Mathf.Sin(angle), -Mathf.Cos(angle));
                Assert.AreEqual(i, ActorDirectionSet.Facing(projection.Project(projection.LogicalDirection(input)), (i + 1) % 8));
                Assert.AreEqual(i, ActorDirectionSet.Facing(Vector2.zero, i));
            }

            foreach (string name in new[] { "Player", "Monster_Basic", "Monster_Swift", "Monster_Heavy", "Boss_Guardian" })
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Prefabs/Combat/{name}.prefab");
                var actor = new SerializedObject(prefab.GetComponent<ActorAnimatorController>());
                var set = (ActorDirectionSet)actor.FindProperty("_directions").objectReferenceValue;
                Assert.IsNotNull(set, name);
                foreach (AnimationClip clip in prefab.GetComponent<Animator>().runtimeAnimatorController.animationClips)
                {
                    var binding = AnimationUtility.GetObjectReferenceCurveBindings(clip).Single(b => b.propertyName == "m_Sprite");
                    foreach (ObjectReferenceKeyframe key in AnimationUtility.GetObjectReferenceCurve(clip, binding))
                    {
                        var source = (Sprite)key.value;
                        Sprite[] frames = Enumerable.Range(0, 8).Select(d => set.Resolve(source, d)).ToArray();
                        Assert.AreEqual(8, frames.Distinct().Count(), clip.name);
                        Assert.IsTrue(frames.All(f => f != null && f.pivot == source.pivot && f.pixelsPerUnit == source.pixelsPerUnit), clip.name);
                    }
                }
            }
        }

        [Test]
        public void ActorPrefabs_KeepDeathVisibleUntilAnimationFinishes()
        {
            GameObject playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
            GameObject monsterPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(MonsterPrefabPath);

            Assert.IsNotNull(playerPrefab);
            Assert.IsNotNull(monsterPrefab);
            Assert.IsFalse(GetHideVisualOnDeath(playerPrefab));
            Assert.IsFalse(GetHideVisualOnDeath(monsterPrefab));

            MonsterController monster = monsterPrefab.GetComponent<MonsterController>();
            SerializedObject serializedMonster = new SerializedObject(monster);
            float delay = serializedMonster.FindProperty("_deathDespawnDelay").floatValue;
            Assert.GreaterOrEqual(delay, 0.6f);
        }

        [Test]
        public void ActorPrefabs_DeclareSourceFacingAndPreviewRightByDefault()
        {
            for (int i = 0; i < RightFacingSourcePrefabPaths.Length; i++)
            {
                AssertFacingContract(RightFacingSourcePrefabPaths[i], true);
            }

            AssertFacingContract(MonsterPrefabPath, false);
        }

        [Test]
        public void ActorAnimatorController_ResolvesHorizontalFlipFromSourceFacing()
        {
            MethodInfo method = typeof(ActorAnimatorController).GetMethod(
                "ResolveFlipX",
                BindingFlags.Static | BindingFlags.NonPublic);
            Assert.IsNotNull(method);
            Assert.IsFalse((bool)method.Invoke(null, new object[] { true, 1f }));
            Assert.IsTrue((bool)method.Invoke(null, new object[] { true, -1f }));
            Assert.IsTrue((bool)method.Invoke(null, new object[] { false, 1f }));
            Assert.IsFalse((bool)method.Invoke(null, new object[] { false, -1f }));
        }

        static void AssertParameter(
            AnimatorController controller,
            string name,
            AnimatorControllerParameterType type)
        {
            AnimatorControllerParameter parameter = controller.parameters.FirstOrDefault(item => item.name == name);
            Assert.IsNotNull(parameter, $"缺少 Animator 参数: {name}");
            Assert.AreEqual(type, parameter.type, name);
        }

        static AnimatorState GetState(AnimatorStateMachine stateMachine, string name)
        {
            AnimatorState state = stateMachine.states
                .Select(item => item.state)
                .FirstOrDefault(item => item.name == name);
            Assert.IsNotNull(state, $"缺少 Animator 状态: {name}");
            return state;
        }

        static void AssertAnyStateTransition(
            AnimatorStateMachine stateMachine,
            AnimatorState destination,
            string parameter)
        {
            bool found = stateMachine.anyStateTransitions.Any(transition =>
                transition.destinationState == destination &&
                transition.conditions.Any(condition => condition.parameter == parameter));
            Assert.IsTrue(found, $"Any State 缺少到 {destination.name} 的 {parameter} 转换");
        }

        static void AssertLocomotionReturns(AnimatorState state)
        {
            string[] destinations = state.transitions
                .Where(transition => transition.destinationState != null)
                .Select(transition => transition.destinationState.name)
                .ToArray();
            CollectionAssert.Contains(destinations, "Idle", $"{state.name} 必须能返回 Idle");
            CollectionAssert.Contains(destinations, "Move", $"{state.name} 必须能返回 Move");
        }

        static bool GetHideVisualOnDeath(GameObject prefab)
        {
            CombatActor actor = prefab.GetComponent<CombatActor>();
            SerializedObject serializedActor = new SerializedObject(actor);
            return serializedActor.FindProperty("_hideVisualOnDeath").boolValue;
        }

        static void AssertFacingContract(string prefabPath, bool sourceFacesRight)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            Assert.IsNotNull(prefab, prefabPath);
            ActorAnimatorController controller = prefab.GetComponent<ActorAnimatorController>();
            SpriteRenderer renderer = prefab.GetComponent<SpriteRenderer>();
            Assert.IsNotNull(controller, prefabPath);
            Assert.IsNotNull(renderer, prefabPath);
            SerializedObject serializedController = new SerializedObject(controller);
            Assert.AreEqual(
                sourceFacesRight,
                serializedController.FindProperty("_sourceFacesRight").boolValue,
                prefabPath);
            Assert.AreEqual(!sourceFacesRight, renderer.flipX, $"{prefabPath} 的默认预览朝向错误");
        }

    }
}
