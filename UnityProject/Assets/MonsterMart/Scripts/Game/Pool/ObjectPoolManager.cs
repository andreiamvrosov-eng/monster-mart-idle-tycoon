using System.Collections.Generic;
using UnityEngine;

namespace MonsterMart.Game
{
    /// <summary>Запас персонажей и предметов: во время игры объекты не создаются и не уничтожаются заново.</summary>
    public sealed class ObjectPoolManager
    {
        private readonly Transform _parking;
        private readonly Dictionary<string, Stack<CharacterRig>> _characters = new Dictionary<string, Stack<CharacterRig>>();
        private readonly Dictionary<string, Stack<ModelInstance>> _models = new Dictionary<string, Stack<ModelInstance>>();

        public ObjectPoolManager(Transform parent)
        {
            _parking = new GameObject("Pool").transform;
            _parking.SetParent(parent, false);
            _parking.gameObject.SetActive(false);
        }

        /// <summary>Сколько объектов было создано за всё время — для проверки, что запас действительно используется.</summary>
        public int Created { get; private set; }

        public CharacterRig TakeCharacter(string kind, Transform parent)
        {
            Stack<CharacterRig> stack;
            if (_characters.TryGetValue(kind, out stack) && stack.Count > 0)
            {
                CharacterRig rig = stack.Pop();
                rig.Transform.SetParent(parent, false);
                rig.Reset();
                return rig;
            }
            Created++;
            return new CharacterRig(kind, parent);
        }

        public void Return(CharacterRig rig)
        {
            Stack<CharacterRig> stack;
            if (!_characters.TryGetValue(rig.Kind, out stack)) _characters[rig.Kind] = stack = new Stack<CharacterRig>();
            rig.Transform.SetParent(_parking, false);
            rig.Transform.localScale = Vector3.one;
            stack.Push(rig);
        }

        public ModelInstance TakeModel(string name, Transform parent)
        {
            Stack<ModelInstance> stack;
            if (_models.TryGetValue(name, out stack) && stack.Count > 0)
            {
                ModelInstance model = stack.Pop();
                model.Transform.SetParent(parent, false);
                model.Transform.localScale = Vector3.one;
                model.Transform.localRotation = Quaternion.identity;
                return model;
            }
            Created++;
            return ModelLibrary.Spawn(name, parent);
        }

        public void Return(ModelInstance model)
        {
            string name = model.Asset.Name;
            Stack<ModelInstance> stack;
            if (!_models.TryGetValue(name, out stack)) _models[name] = stack = new Stack<ModelInstance>();
            model.Transform.SetParent(_parking, false);
            stack.Push(model);
        }

        /// <summary>Подготовить персонажей заранее, чтобы первое появление не вызвало рывка.</summary>
        public void Warm(string kind, int count)
        {
            var made = new List<CharacterRig>();
            for (int i = 0; i < count; i++) made.Add(TakeCharacter(kind, _parking));
            foreach (CharacterRig rig in made) Return(rig);
        }
    }
}
