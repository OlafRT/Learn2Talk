using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Learn2Talk.Communication.Editor
{
    public static class VocabularyCatalogue
    {
        private const string Root = "Assets/Olaf Stuff/Communication";
        // Transcribed by category from the supplied spreadsheet image. Duplicate spellings keep separate usages.
        private static readonly string[] Sheet =
        {
            "table,remote,fart,chair,wall,bear,cow,cat,friend,toilet,poop,pants",
            "fart,smell,jump,walk,love,hate,smile,sniff,wash,poop",
            "stinky,smelly,blue,black,green,brown,awful,disgusting,pretty,quiet,deadly,silent",
            "slowly,quickly,quietly,silently,stupidly,almost",
            "they,you,me,I,someone,we,us,he,she,it,one,who,what",
            "the,many,my",
            "under,over,above,during,after",
            "but,although",
            "hey,ouch,hello"
        };
        private static readonly string[] Extras =
        {
            "banana,socks,teddy,dinosaur,booger,belly,monster,grandma,grandpa,mummy,daddy,baby,teacher,duck,chicken,pickle,broccoli,biscuit,cookie,pudding,jelly,worm,slug,snail,spider,bug,butt,bum,bellybutton,underpants,nappy,diaper,potty,snot,burp,hiccup,giggle,bubbles,cuddle,kiss,hug,princess,pirate,dragon,unicorn,robot,cheese,sausage,pancake,cupcake,cake,milk,juice,water,soup,porridge,toy,ball,block,crayon,blanket,bed,bath,shoes,hair,nose,toes,feet,tummy,sand,puddle,treasure,snow,sunshine,rain,rainbow,vacuum,toothbrush,slime,elephant,hamster,puppy,kitten,dog,carrot,potato,spaghetti,yoghurt,bogey",
            "eat,sleep,dance,wriggle,wiggle,tickle,hug,kiss,lick,bite,drool,burp,sneeze,giggle,whisper,shout,scream,cry,cuddle,share,steal,hide,chase,splash,squish,stomp,roar,wobble,roll,crawl,sit,throw,drop,poke,gobble,munch,toot,help,squeeze,touch,drink,laugh,hop,spin,frown,pout,sulk,want,need",
            "sticky,squishy,wobbly,tiny,huge,soggy,slimy,fluffy,grumpy,hungry,sleepy,angry,happy,silly,wet,dry,dirty,clean,naked,itchy, ticklish,gooey,crunchy,yucky,yummy,delicious,naughty,brave,friendly,gigantic,wonky,pink,purple,yellow,red,orange,spotty,fuzzy,round,soft,loud",
            "loudly,gently,happily,sadly,backwards,upstairs,downstairs,again,together,very,really,secretly,angrily,bravely,everywhere,wiggly",
            "mine,yours,ours,nobody,everybody",
            "a,an,your,his,her,our,some,this,that,these,those,another,every,no",
            "in,on,behind,beside,with,without,near,inside,outside,before,between,around,through",
            "and,or,because,so,if,when",
            "oops,yay,yuck,ew,hooray,whee,uh-oh,whoops,shh,bye,please,thanks,peekaboo,ta-da"
        };
        private static readonly HashSet<string> Starter = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Noun:mom", "Noun:dad", "Noun:car", "Noun:dog", "Noun:moon"
        };
        private static bool In(string word, string csv) => Array.IndexOf(csv.Split(','), word) >= 0;

        [MenuItem("Learn2Talk/Expand Vocabulary")]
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
                foreach (string text in Extras[c].Split(',')) if (Add(db, text.Trim(), (WordCategory)c)) added++;
            }
            foreach(string noun in new[]{"mom","dad","car","moon"}) if(Add(db,noun,WordCategory.Noun)) added++;
            if(Add(db,"move",WordCategory.Verb)) added++;
            foreach(string adverb in new[]{"where","not"}) if(Add(db,adverb,WordCategory.Adverb)) added++;
            if(Add(db,"Fuck",WordCategory.Interjection)) added++;
            foreach (var word in db.words)
            {
                word.initiallyKnown = Starter.Contains(word.category + ":" + word.text);
                if (word.text.Equals("Fuck", StringComparison.OrdinalIgnoreCase))
                {
                    word.storyOnly = true;
                    word.discoveryMessage = "Word of Power learned: FUCK (Interjection)";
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
            var word = ScriptableObject.CreateInstance<WordDefinition>();
            word.id = "word-" + category.ToString().ToLowerInvariant() + "-" + text.ToLowerInvariant();
            word.text = text; word.category = category; word.emotions = Emotions(text.ToLowerInvariant());
            Grammar(word);
            string path = Root + "/Data/Words/" + word.id + ".asset";
            var existing = AssetDatabase.LoadAssetAtPath<WordDefinition>(path);
            if (existing != null) { UnityEngine.Object.DestroyImmediate(word); word = existing; }
            else AssetDatabase.CreateAsset(word, path);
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
            return e;
        }
        private static void Grammar(WordDefinition word)
        {
            string text = word.text.ToLowerInvariant();
            if (word.category == WordCategory.Verb)
            {
                word.acceptedSubjects = "I|you|we|they|plural";
                word.verbUse = VerbUse.Transitive;
                if (In(text,"fart,jump,walk,smile,poop,sleep,dance,wriggle,wiggle,drool,burp,sneeze,giggle,cry,stomp,roar,wobble,crawl,sit,toot,laugh,hop,spin,frown,pout,sulk")) word.verbUse = VerbUse.Intransitive;
                if (In(text,"sniff,wash,eat,whisper,shout,scream,hide,splash,roll,drink,munch,gobble")) word.verbUse |= VerbUse.Intransitive;
                if (text == "smell") word.verbUse = VerbUse.Linking | VerbUse.Transitive | VerbUse.Intransitive;
            }
            if (word.category == WordCategory.Noun)
            {
                word.number = In(text,"pants,socks,underpants,bubbles,shoes,toes,feet") ? GrammaticalNumber.Plural : GrammaticalNumber.Singular;
                word.canStandAlone = In(text,"poop,snot,slime,cheese,spaghetti,yoghurt,jelly,milk,juice,water,soup,porridge,hair,sand,snow,sunshine,rain,grandma,grandpa,mummy,daddy");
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
