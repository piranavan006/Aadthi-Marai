using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;

namespace AadthiMarai.GuardianAI
{
    [Serializable] public sealed class GuardianFact
    {
        public string id, title, category, english, tamil;
        public string[] keywords, protectedTerms;
        public int minStage, maxStage = -1;
    }
    [Serializable] public sealed class GuardianKnowledgeFile { public GuardianFact[] entries; }
    [Serializable] public sealed class GuardianProgress
    {
        public int stage;
        public string location = "Temple approach";
        public string StageName => StageNames[Mathf.Clamp(stage, 0, StageNames.Length - 1)];
        public static readonly string[] StageNames = {
            "Jungle crossing", "Mountain shrine", "Return with the ancient blade", "Temple entrance",
            "Stone guardians", "Temple key", "Explore the clue chamber", "Central clue revealed",
            "Carry the clue to the wall", "First infinity fragment revealed", "First fragment collected"
        };
    }
    public sealed class GuardianRetrieval
    {
        public string question, fallback;
        public bool tamil, sealedKnowledge;
        public GuardianProgress progress;
        public readonly List<GuardianFact> facts = new List<GuardianFact>();
    }

    // Keyword RAG: every candidate is filtered by trusted gameplay progress
    // before scoring. No future puzzle text reaches the generation request.
    public sealed class GuardianKnowledge
    {
        readonly List<GuardianFact> all = new List<GuardianFact>();
        static readonly Regex Words = new Regex(@"[^\p{L}\p{M}\p{Nd}]+", RegexOptions.Compiled);
        static readonly HashSet<string> Stop = new HashSet<string>(new[] {
            "the","a","an","is","are","can","i","my","me","do","how","what","where","to","in","of","and","for","it","please","mcn","da","enakku","enna"
        });
        public int Count => all.Count;
        public IReadOnlyList<GuardianFact> Facts => all;
        public static string Normalize(string value) => Words.Replace((value ?? "").ToLowerInvariant().Normalize(NormalizationForm.FormC), " ").Trim();
        public static bool IsTamil(string text) => (text ?? "").Any(c => c >= '\u0B80' && c <= '\u0BFF');
        public static GuardianKnowledge Load()
        {
            var knowledge = new GuardianKnowledge();
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var asset in Resources.LoadAll<TextAsset>("GuardianAI/Knowledge_Base").OrderBy(a => a.name))
            {
                var file = JsonUtility.FromJson<GuardianKnowledgeFile>(asset.text);
                if (file?.entries == null) throw new InvalidOperationException("Invalid Guardian knowledge file: " + asset.name);
                foreach (var fact in file.entries)
                {
                    if (fact == null || string.IsNullOrWhiteSpace(fact.id) || !ids.Add(fact.id) ||
                        string.IsNullOrWhiteSpace(fact.english) || string.IsNullOrWhiteSpace(fact.tamil) || fact.minStage < 0 ||
                        (fact.maxStage >= 0 && fact.maxStage < fact.minStage))
                        throw new InvalidOperationException("Invalid or duplicate Guardian fact in " + asset.name);
                    knowledge.all.Add(fact);
                }
            }
            if (knowledge.Count == 0) throw new InvalidOperationException("Guardian knowledge is empty.");
            return knowledge;
        }
        public bool Allowed(GuardianFact fact, int stage) => fact.minStage <= stage && (fact.maxStage < 0 || stage <= fact.maxStage);
        public GuardianRetrieval Retrieve(string question, GuardianProgress progress)
        {
            if (progress == null) throw new ArgumentNullException(nameof(progress));
            if (string.IsNullOrWhiteSpace(question) || question.Length > 512) throw new ArgumentException("Ask a question using 1–512 characters.");
            // Snapshot mutable progress: an asynchronous response cannot silently
            // inherit a stage selected later in the test lab or reached in game.
            var result = new GuardianRetrieval { question = question.Trim(), tamil = IsTamil(question),
                progress = new GuardianProgress { stage = Mathf.Clamp(progress.stage, 0, 10), location = progress.location } };
            string normalized = Normalize(question);
            var next = all.FirstOrDefault(f => f.id == "next." + result.progress.stage);
            // Explicit requests for sealed subjects get a current-stage hint,
            // rather than a model call containing the user's future-puzzle text.
            result.sealedKnowledge = all.Any(f => f.minStage > result.progress.stage && (f.protectedTerms ?? Array.Empty<string>())
                .Any(term => Normalize(term).Length > 2 && normalized.Contains(Normalize(term))));
            if (result.sealedKnowledge)
            {
                if (next != null) result.facts.Add(next);
                result.fallback = result.tamil ? "அந்த நினைவு இன்னும் திறக்கப்படவில்லை. " : "That memory remains sealed for now. ";
                result.fallback += next == null ? "" : result.tamil ? next.tamil : next.english;
                return result;
            }
            var tokens = Normalize(question).Split(' ').Where(t => t.Length > 1 && !Stop.Contains(t)).Distinct().ToArray();
            bool nextQuestion = new[] { "next", "where", "stuck", "hint", "help", "aduthu", "enga", "எங்கே", "அடுத்து", "உதவி", "குறிப்பு" }.Any(normalized.Contains);
            var scored = new List<KeyValuePair<GuardianFact, float>>();
            foreach (var fact in all)
            {
                if (!Allowed(fact, result.progress.stage)) continue;
                if (fact.id.StartsWith("next.", StringComparison.Ordinal) && fact != next) continue;
                string document = Normalize(fact.title + " " + fact.english + " " + fact.tamil + " " + string.Join(" ", fact.keywords ?? Array.Empty<string>()));
                var terms = new HashSet<string>(document.Split(' '));
                float score = tokens.Count(terms.Contains);
                foreach (var keyword in fact.keywords ?? Array.Empty<string>())
                    if (Normalize(keyword).Length > 2 && normalized.Contains(Normalize(keyword))) score += 4f;
                if (fact == next && nextQuestion) score += 8f;
                if (score >= 2f) scored.Add(new KeyValuePair<GuardianFact, float>(fact, score));
            }
            foreach (var pair in scored.OrderByDescending(p => p.Value).ThenBy(p => p.Key.id).Take(3)) result.facts.Add(pair.Key);
            result.fallback = result.facts.Count == 0
                ? result.tamil ? "பயணியே, இதற்கான தகவல் என் ஆலய நினைவுகளில் இல்லை. உன் தற்போதைய பாதை, கட்டுப்பாடுகள் அல்லது குறிப்புகளைப் பற்றிக் கேள்."
                    : "Traveller, that knowledge is absent from my temple records. Ask about your current path, controls, or clues."
                : string.Join("\n\n", result.facts.Take(2).Select(f => result.tamil ? f.tamil : f.english));
            return result;
        }
        public string BuildContext(GuardianRetrieval retrieval)
        {
            var b = new StringBuilder();
            b.AppendLine("CURRENT STAGE: " + retrieval.progress.StageName);
            b.AppendLine("CURRENT LOCATION: " + retrieval.progress.location);
            foreach (var fact in retrieval.facts)
            {
                if (!Allowed(fact, retrieval.progress.stage)) throw new InvalidOperationException("Sealed fact reached context.");
                b.AppendLine("[" + fact.id + "] " + (retrieval.tamil ? fact.tamil : fact.english));
            }
            return b.ToString();
        }
        public bool SafeAnswer(string answer, GuardianRetrieval retrieval)
        {
            if (string.IsNullOrWhiteSpace(answer) || answer.Length > 1800) return false;
            if (retrieval.tamil && !IsTamil(answer)) return false;
            string normalized = Normalize(answer);
            return !all.Where(f => f.minStage > retrieval.progress.stage).SelectMany(f => f.protectedTerms ?? Array.Empty<string>())
                .Any(term => Normalize(term).Length > 2 && normalized.Contains(Normalize(term)));
        }
    }
}
