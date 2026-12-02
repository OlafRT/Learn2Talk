using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Learn2Talk.Communication.Editor
{
    public static class VocabularyCatalogue
    {
        private const string Root = "Assets/Olaf Stuff/Communication";
        // Definitive team vocabulary plus the approved words with existing recordings.
        private static readonly string[] Sheet =
        {
            "table,remote,fart,chair,wall,teddy,moo-moo,kitty,buddy,potty,poop,pants,diaper,food,dog,dinosaur,mommy,daddy,ball,milk,apocalypse,binky,boo-boo,choo-choo,poopzilla,fartnado,snugglemonster,existentialism,bear,cat,cow,doggy,friend,num-num,toilet",
            "fart,toot,smell,jump,walk,love,hate,smile,sniff,wash,poo-poo,eat,drink,cry,hug,want,bite,sleep,disintegrate,annihilate,Fuck,burp,crawl,chase,drool,lick,kiss,dance,poop",
            "stinky,wet,blue,black,green,brown,stinkalicious,yucky,pretty,quiet,scared,hungry,angry,brave,clean,sleepy,deadly,yummy,dirty,dry,fluffy,friendly,super-duper,gigantic,gooey,grumpy,happy,yellow,awful,crunchy,delicious,disgusting,fuzzy,silent,smelly",
            "slowly,fast,quietly,silently,stupidly,almost,now,again,really,never,together,angrily,backwards,bravely,everywhere,gently,happily,loudly,not,quickly,sadly,secretly,roughly,very,where,wiggly,outside",
            "they,you,me,I,someone,everybody,mine,he,she,it,nobody,one,what,who,ours,us,yours,we",
            "the,many,my,a,your,some,no,this,that,more,what",
            "under,over,above,during,after,in,on,with,without,behind,inside,around,before,beside,between,near,outside,through",
            "but,although,and,or,because,so,if,when",
            "hey,ouch,hello,waaah,oops,yay,wow,yuck,aww,shh,boo,KABOOOOM,ABRACADABRA,goo-goo ga-ga,Fuck"
        };
        private static readonly HashSet<string> Starter = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Noun:mommy", "Noun:daddy", "Noun:dog", "Noun:ball", "Noun:teddy"
        };
        private static bool In(string word, string csv) => Array.IndexOf(csv.Split(','), word) >= 0;

        [MenuItem("Learn2Talk/Sync Definitive Vocabulary")]
        public static void ExpandVocabulary()
        {
            var db = AssetDatabase.LoadAssetAtPath<WordDatabase>(Root + "/Data/WordDatabase.asset");
            int added = Populate(db); AssetDatabase.SaveAssets();
            Debug.Log($"Vocabulary: {db.words.Count} usages, {added} added, {Starter.Count} starting words; spreadsheet missing: {MissingSheetWords(db).Length}.");
        }
        public static int Populate(WordDatabase db)
        {
            if (db == null) throw new ArgumentNullException(nameof(db));
            int added = 0;
            for (int c = 0; c < Sheet.Length; c++)
            {
                foreach (string text in Sheet[c].Split(',')) if (Add(db, text.Trim(), (WordCategory)c)) added++;
            }
            var allowed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int c = 0; c < Sheet.Length; c++)
                foreach (string text in Sheet[c].Split(',')) allowed.Add(((WordCategory)c) + ":" + text);
            db.words.RemoveAll(w => w == null || !allowed.Contains(w.category + ":" + w.text));
            foreach (var word in db.words)
            {
                word.initiallyKnown = Starter.Contains(word.category + ":" + word.text);
                if (word.text.Equals("Fuck", StringComparison.OrdinalIgnoreCase))
                {
                    word.storyOnly = true;
                    word.discoveryMessage = word.category == WordCategory.Interjection ? "Word of Power learned: FUCK (Interjection)" : "";
                    word.emotions = new EmotionValues { mean = 10, scary = 2, silly = 4 };
                }
                EditorUtility.SetDirty(word);
            }
            EditorUtility.SetDirty(db); return added;
        }
        public static string[] MissingSheetWords(WordDatabase db)
        {
            var missing = new List<string>();
            for (int c = 0; c < Sheet.Length; c++)
                foreach (string text in Sheet[c].Split(','))
                    if (!db.words.Exists(w => w != null && w.category == (WordCategory)c && string.Equals(w.text, text, StringComparison.OrdinalIgnoreCase)))
                        missing.Add(((WordCategory)c) + ":" + text);
            return missing.ToArray();
        }
        private static bool Add(WordDatabase db, string text, WordCategory category)
        {
            if (db.words.Exists(w => w != null && w.category == category && string.Equals(w.text, text, StringComparison.OrdinalIgnoreCase))) return false;
            string oldText = category == WordCategory.Noun && text == "mommy" ? "mom" :
                category == WordCategory.Noun && text == "kitty" ? "cat" :
                category == WordCategory.Noun && text == "buddy" ? "friend" :
                category == WordCategory.Noun && text == "moo-moo" ? "cow" :
                category == WordCategory.Verb && text == "poo-poo" ? "poop" :
                category == WordCategory.Adjective && text == "scared" ? "scary" : null;
            var renamed = oldText == null ? null : db.words.Find(w => w.category == category && w.text.Equals(oldText, StringComparison.OrdinalIgnoreCase));
            if (renamed != null)
            {
                renamed.text = text; renamed.voiceClip = null; Grammar(renamed); EditorUtility.SetDirty(renamed); return false;
            }
            var word = ScriptableObject.CreateInstance<WordDefinition>();
            string baseId = "word-" + category.ToString().ToLowerInvariant() + "-" + text.ToLowerInvariant();
            word.id = baseId;
            int suffix = 2;
            while (db.words.Exists(w => w.id == word.id)) word.id = baseId + "-" + suffix++;
            word.text = text; word.category = category; word.emotions = Emotions(text.ToLowerInvariant());
            Grammar(word);
            string path = Root + "/Data/Words/" + word.id + ".asset";
            var existing = AssetDatabase.LoadAssetAtPath<WordDefinition>(path);
            if (existing != null && existing.category == category && existing.text.Equals(text, StringComparison.OrdinalIgnoreCase))
            { UnityEngine.Object.DestroyImmediate(word); word = existing; }
            else AssetDatabase.CreateAsset(word, AssetDatabase.GenerateUniqueAssetPath(path));
            db.words.Add(word); return true;
        }
        private static EmotionValues Emotions(string word)
        {
            var e = new EmotionValues();
            if (In(word,"fart,poop,butt,bum,booger,bogey,snot,burp,toot,underpants,naked,pants,bellybutton,potty,nappy,diaper,drool")) e.silly = 8;
            if (In(word,"banana,pickle,sausage,spaghetti,pudding,worm,slug,snail,bubbles,hiccup,wiggle,wriggle,wobble,giggle,tickle,squish,gobble,roar,splash,hop,spin,gooey,wonky,spotty,wiggly")) e.silly = 6;
            if (In(word,"stinky,smelly,yucky,disgusting,slimy,soggy,dirty,slime,broccoli")) { e.silly = 5; e.mean = 2; }
            if (In(word,"monster,dragon,deadly,spider,scream")) e.scary = 8;
            if (In(word,"vacuum,bear,dinosaur,pirate,angry,shout,angrily,loudly")) e.scary = 4;
            if (In(word,"bite,steal,naughty,awful,stupidly")) e.mean = 7;
            if (word == "deadly") e.mean = 4;
            if (In(word,"cry,sadly,frown,pout,sulk,grumpy,nobody")) e.sad = 7;
            if (In(word,"hug,kiss,cuddle,share,help,friendly,pretty,please,thanks,grandma,grandpa,mummy,daddy")) e.kind = 8;
            if (In(word,"happy,happily,smile,yummy,delicious,soft,fluffy,fuzzy,brave,bravely,gently,together,puppy,kitten,teddy,unicorn,rainbow,sunshine")) e.kind = 5;
            if (In(word,"yay,hooray,whee,peekaboo,ta-da")) { e.silly = 7; e.kind = 4; }
            if (In(word,"bye,hello,hey")) e.greeting = 8;
            if (In(word,"oops,whoops,uh-oh,yuck,ew")) e.silly = 5;
            if (word == "hate") e.mean = 7;
            if (word == "love") e.kind = 8;
            if (In(word,"mommy,buddy,snugglemonster,aww")) e.kind = 8;
            if (In(word,"moo-moo,boo-boo,choo-choo,binky,poopzilla,fartnado,poo-poo,stinkalicious,super-duper,goo-goo ga-ga,ABRACADABRA".ToLowerInvariant())) e.silly = 8;
            if (In(word,"apocalypse,poopzilla,fartnado,scared,kaboooom")) e.scary = 8;
            if (In(word,"disintegrate,annihilate")) { e.mean = 9; e.scary = 7; }
            if (In(word,"angry,grumpy")) e.mean = 5;
            if (word == "stinkalicious") e.mean = 2;
            if (word == "waaah") e.sad = 8;
            if (word == "wow") e.silly = 6;
            if (In(word,"doggy,cat,friend")) e.kind = 5;
            if (word == "num-num") { e.kind = 3; e.silly = 7; }
            return e;
        }
        private static void Grammar(WordDefinition word)
        {
            string text = word.text.ToLowerInvariant();
            if (word.category == WordCategory.Verb)
            {
                word.acceptedSubjects = "I|you|we|they|plural";
                word.verbUse = VerbUse.Transitive;
                if (In(text,"fart,jump,walk,smile,poo-poo,poop,sleep,dance,wriggle,wiggle,drool,burp,sneeze,giggle,cry,stomp,roar,wobble,crawl,sit,toot,laugh,hop,spin,frown,pout,sulk")) word.verbUse = VerbUse.Intransitive;
                if (In(text,"sniff,wash,eat,whisper,shout,scream,hide,splash,roll,drink,munch,gobble")) word.verbUse |= VerbUse.Intransitive;
                if (text == "smell") word.verbUse = VerbUse.Linking | VerbUse.Transitive | VerbUse.Intransitive;
            }
            if (word.category == WordCategory.Noun)
            {
                word.number = In(text,"pants,socks,underpants,bubbles,shoes,toes,feet") ? GrammaticalNumber.Plural : GrammaticalNumber.Singular;
                word.canStandAlone = In(text,"poop,food,num-num,existentialism,mommy,snot,slime,cheese,spaghetti,yoghurt,jelly,milk,juice,water,soup,porridge,hair,sand,snow,sunshine,rain,grandma,grandpa,mummy,daddy");
            }
            if (word.category == WordCategory.Pronoun)
            {
                if (In(text,"he,she,someone,everybody,nobody")) word.pronounCase = PronounCase.Subject;
                if (In(text,"me,us")) word.pronounCase = PronounCase.Object;
                if (In(text,"he,she,it,one,someone,everybody,nobody")) word.number = GrammaticalNumber.Singular;
                if (In(text,"us,we,they,ours")) word.number = GrammaticalNumber.Plural;
            }
            if (word.category == WordCategory.Determiner)
            {
                if (In(text,"a,an,this,that,every,another")) word.determinerNumber = GrammaticalNumber.Singular;
                if (In(text,"many,these,those")) word.determinerNumber = GrammaticalNumber.Plural;
            }
        }
    }
}
