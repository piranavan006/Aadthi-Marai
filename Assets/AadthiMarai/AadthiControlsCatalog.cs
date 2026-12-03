using UnityEngine;

// A shared list for the title-screen guide and the in-game settings guide.
// Context-dependent controls describe where the action is available.
public static class AadthiControlsCatalog
{
    public struct Entry
    {
        public readonly string key, english, tamil, sinhala;
        public Entry(string k,string en,string ta,string si){key=k;english=en;tamil=ta;sinhala=si;}
        public string Description(int language){return language==1?tamil:language==2?sinhala:english;}
    }
    public static readonly Entry[] Entries={
        new Entry("WASD / ARROWS","Move","நகர்வு","ගමන් කරන්න"),
        new Entry("MOUSE","Look around","சுற்றிப் பார்","වටපිට බලන්න"),
        new Entry("SHIFT / CAPS LOCK","Run / toggle run","ஓடு / ஓட்டத்தை மாற்று","දුවන්න / දිවීම මාරු කරන්න"),
        new Entry("SPACE","Jump","குதி","පනින්න"),
        new Entry("CTRL + RUN","Slide while running","ஓடும்போது சறுக்கு","දුවන විට ලිස්සන්න"),
        new Entry("E","Draw / sheath katana","கட்டானாவை எடு / உறையிடு","කටානාව අදින්න / කොපුවට දමන්න"),
        new Entry("LEFT CLICK / J","Attack with drawn katana","கட்டானாவால் தாக்கு","කටානාවෙන් පහර දෙන්න"),
        new Entry("HOLD LEFT CLICK + X","Aim lightning, then release left click (2 uses)","கிளிக்கைப் பிடித்து X அழுத்தி குறிவைத்து விடவும் (2 முறை)","ක්ලික් අල්ලා X ඔබා ඉලක්ක කර මුදා හරින්න (වාර 2)"),
        new Entry("V","Switch ancient blade after finding it","கண்டுபிடித்த பின் பழங்கால வாளுக்கு மாறு","සොයාගත් පසු පැරණි කඩුවට මාරු වන්න"),
        new Entry("F","Interact / read / use nearby objects","அருகிலுள்ள பொருளைப் பயன்படுத்து / படி","අසල ඇති දේ භාවිතා කරන්න / කියවන්න"),
        new Entry("K","Take torch / use temple key nearby","தீப்பந்தத்தை எடு / அருகில் கோவில் சாவியைப் பயன்படுத்து","පන්දම ගන්න / අසලදී දේවාල යතුර භාවිතා කරන්න"),
        new Entry("T","Pick up a nearby medkit","அருகிலுள்ள மருந்துப் பெட்டியை எடு","අසල ඇති ප්‍රථමාධාර පෙට්ටිය ගන්න"),
        new Entry("Q","Use a medkit","மருந்துப் பெட்டியைப் பயன்படுத்து","ප්‍රථමාධාර භාවිතා කරන්න"),
        new Entry("M","Open / close field map","வரைபடத்தைத் திற / மூடு","සිතියම විවෘත / වසන්න"),
        new Entry("B","Open / close backpack","முதுகுப்பையைத் திற / மூடு","ගමන් මල්ල විවෘත / වසන්න"),
        new Entry("R","Locate yourself on the open map","திறந்த வரைபடத்தில் உங்கள் இடத்தைக் காட்டு","විවෘත සිතියමේ ඔබේ ස්ථානය පෙන්වන්න"),
        new Entry("MOUSE WHEEL","Zoom the open map","திறந்த வரைபடத்தைப் பெரிதாக்கு / சிறிதாக்கு","විවෘත සිතියම විශාල / කුඩා කරන්න"),
        new Entry("H","Open clue-room field notes","தடய அறையின் குறிப்புகளைத் திற","ඉඟි කාමරයේ සටහන් විවෘත කරන්න"),
        new Entry("LEFT / RIGHT","Change pages in clue-room notes","தடய அறைக் குறிப்புகளின் பக்கத்தை மாற்று","ඉඟි සටහන්වල පිටුව මාරු කරන්න"),
        new Entry("P","Turn / choose a nearby puzzle stone","அருகிலுள்ள புதிர்க் கல்லை மாற்று / தேர்ந்தெடு","අසල ප්‍රහේලිකා ගල හරවන්න / තෝරන්න"),
        new Entry("1 / 2 / 3 / 4","Change the outer gate symbols","வெளிக் கதவின் குறிகளை மாற்று","පිටත දොරටුවේ සලකුණු වෙනස් කරන්න"),
        new Entry("BACKSPACE","Leave the outer gate puzzle","வெளிக் கதவுப் புதிரிலிருந்து வெளியேறு","පිටත දොරටු ප්‍රහේලිකාවෙන් ඉවත් වන්න"),
        new Entry("G","Collect the revealed clue nearby","அருகில் வெளிப்பட்ட தடயத்தை எடு","අසල හෙළි වූ ඉඟිය ගන්න"),
        new Entry("J","Show collected clue journal","சேகரித்த தடயக் குறிப்பைப் பார்","එකතු කළ ඉඟි සටහන පෙන්වන්න"),
        new Entry("C","Show bridge clue after collecting it","பெற்ற பாலக் குறிப்பைக் காட்டு","ලබාගත් පාලම් ඉඟිය පෙන්වන්න"),
        new Entry("Z","Use nearby river zipline","அருகிலுள்ள ஆற்று zipline-ஐப் பயன்படுத்து","අසල ඇති ගඟේ සිප්ලයිනය භාවිතා කරන්න"),
        new Entry("ESC","Settings / close menu","அமைப்புகள் / மெனுவை மூடு","සැකසුම් / මෙනුව වසන්න")
    };
    public static int Language => Mathf.Clamp(PlayerPrefs.GetInt("AM.Royal.Language",0),0,2);
}
