using System.Collections.Generic;
using UnityEngine;

namespace BouncyUFO
{
    /// <summary>
    /// 열린 창의 층(11/29). Canvas 창(UIPanel)이 열릴 때 하나씩 쌓인다. 0이면 열린 창이 없다(로비 UFO 누르기 등은 0일 때만).
    /// </summary>
    public static class UiLayer
    {
        private static readonly Stack<int> stack = new Stack<int>();
        private static int next = 1;

        public static int Current => stack.Count > 0 ? stack.Peek() : 0;

        public static int Push()
        {
            int id = next++;
            stack.Push(id);
            return id;
        }

        /// <summary>층을 뺀다. 맨 위가 아니어도(창이 순서와 다르게 닫혀도) 그 층만 빠진다(11/29).</summary>
        public static void Pop(int id)
        {
            if (stack.Count == 0) return;
            if (stack.Peek() == id) { stack.Pop(); return; }
            if (!stack.Contains(id)) return;
            var keep = stack.ToArray(); // 위 → 아래
            stack.Clear();
            for (int i = keep.Length - 1; i >= 0; i--) if (keep[i] != id) stack.Push(keep[i]);
        }

        /// <summary>장면이 바뀌면 처음부터.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Reset()
        {
            stack.Clear();
            next = 1;
        }
    }
}
