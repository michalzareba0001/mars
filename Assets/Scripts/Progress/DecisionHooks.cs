using System;
using System.Collections.Generic;

namespace MarsColony.Progress
{
    /// <summary>
    /// Specjalne skutki decyzji, których nie da się opisać liczbami w DecisionDefinition
    /// (np. D2 – 50% szans na fałszywy alarm, D5 – tryb wierceń). Systemy rejestrują je po id decyzji.
    /// </summary>
    public static class DecisionHooks
    {
        private static readonly Dictionary<string, Action<int, ColonyProgram>> Hooks = new Dictionary<string, Action<int, ColonyProgram>>();

        public static void Register(string decisionId, Action<int, ColonyProgram> hook)
        {
            if (!string.IsNullOrEmpty(decisionId) && hook != null) Hooks[decisionId] = hook;
        }

        public static void Apply(string decisionId, int option, ColonyProgram program)
        {
            if (decisionId != null && Hooks.TryGetValue(decisionId, out Action<int, ColonyProgram> hook)) hook(option, program);
        }
    }
}
