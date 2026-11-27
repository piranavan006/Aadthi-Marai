using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using TMPro;
using UnityEngine;
namespace AadthiMarai.Royal {
public sealed class RoyalAccountFlow : MonoBehaviour {
 public RoyalUI ui;
 public RoyalSocialAuth social;
 public GameObject accountPage,agePage,loadingPage;
 public TMP_Dropdown accountLanguage,ageLanguage,day,month,year;
 public TMP_Text accountStatus,nameStatus,ageStatus,computedAge,ageId,accountSummary,homeStatus;
 public UnityEngine.UI.Button googleButton,facebookButton,guestButton,cancelSignInButton;
 public string CurrentProvider { get; private set; }
 public string CurrentIdentity { get; private set; }
 public bool IsOnboarded { get; private set; }
 public bool Busy { get; private set; }
 public bool Initialized { get; private set; }
 public GameObject guestIdPage { get; private set; }
 public TMP_InputField guestIdInput { get; private set; }
 TMP_Text guestIdStatus;
 string guestIdError="";
 const int MinimumAge=15;
 string scope="",accountError="",nameError="",ageError="",homeError="";
 int lastLocale=-1,baseYear;
 bool refreshingDate;
 CancellationTokenSource signIn;
 readonly Dictionary<string,string[]> phrases=new Dictionary<string,string[]> {
 {"accountTitle",new[]{"CREATE YOUR PLAYER ACCOUNT","உங்கள் வீரர் கணக்கைத் தொடங்குங்கள்","ඔබේ ක්‍රීඩක ගිණුම අරඹන්න"}},
 {"accountIntro",new[]{"Choose how you want to continue","தொடரும் முறையைத் தேர்ந்தெடுக்கவும்","ඉදිරියට යන ආකාරය තෝරන්න"}},
 {"google",new[]{"CONTINUE WITH GOOGLE","GOOGLE மூலம் தொடர்க","GOOGLE සමඟ ඉදිරියට"}},
 {"facebook",new[]{"CONTINUE WITH FACEBOOK","FACEBOOK மூலம் தொடர்க","FACEBOOK සමඟ ඉදිරියට"}},
 {"guest",new[]{"CONTINUE AS GUEST","விருந்தினராகத் தொடர்க","අමුත්තෙකු ලෙස ඉදිරියට"}},
 {"guestNote",new[]{"Guest progress is saved on this device.","விருந்தினர் முன்னேற்றம் இந்தச் சாதனத்தில் சேமிக்கப்படும்.","අමුත්තන්ගේ ප්‍රගතිය මෙම උපාංගයේ සුරැකේ."}},
 {"nameTitle",new[]{"PLAYER PROFILE","வீரர் விவரம்","ක්‍රීඩක පැතිකඩ"}},
 {"namePrompt",new[]{"King Cholan wants to know your name","சோழ மன்னர் உங்கள் பெயரை அறிய விரும்புகிறார்","චෝළ රජු ඔබේ නම දැනගැනීමට කැමතියි"}},
 {"namePrivacy",new[]{"Your profile is saved on this device.","உங்கள் விவரம் இந்தச் சாதனத்தில் சேமிக்கப்படும்.","ඔබේ පැතිකඩ මෙම උපාංගයේ සුරැකේ."}},
 {"nameHint",new[]{"Your name...","உங்கள் பெயர்...","ඔබේ නම..."}},
 {"nameError",new[]{"Enter a name with 2–24 letters or numbers. Spaces, _ and - are allowed.","2–24 எழுத்துகள் அல்லது எண்களுடன் பெயரை எழுதவும். இடைவெளி, _ மற்றும் - பயன்படுத்தலாம்.","අකුරු හෝ ඉලක්කම් 2–24ක් සහිත නමක් ඇතුළත් කරන්න. හිස්තැන්, _ සහ - භාවිත කළ හැක."}},
 {"next",new[]{"NEXT","அடுத்து","ඊළඟ"}},
 {"ageTitle",new[]{"YOUR AGE","உங்கள் வயது","ඔබේ වයස"}},
 {"agePrompt",new[]{"King Cholan wants to know your age","சோழ மன்னர் உங்கள் வயதை அறிய விரும்புகிறார்","චෝළ රජු ඔබේ වයස දැනගැනීමට කැමතියි"}},
 {"dobHint",new[]{"Choose your date of birth","உங்கள் பிறந்த தேதியைத் தேர்ந்தெடுக்கவும்","ඔබේ උපන් දිනය තෝරන්න"}},
 {"day",new[]{"Day","நாள்","දිනය"}},
 {"month",new[]{"Month","மாதம்","මාසය"}},
 {"year",new[]{"Year","ஆண்டு","වසර"}},
 {"ageResult",new[]{"Your age: {0}","உங்கள் வயது: {0}","ඔබේ වයස: {0}"}},
 {"dobError",new[]{"Choose a valid date of birth. Your age must be between 1 and 120.","சரியான பிறந்த தேதியைத் தேர்ந்தெடுக்கவும். வயது 1 முதல் 120 வரை இருக்க வேண்டும்.","වලංගු උපන් දිනයක් තෝරන්න. වයස 1 සිට 120 දක්වා විය යුතුය."}},
 {"agePrivacy",new[]{"Saved on this device. Date of birth is profile information, not verified proof of age.","இந்தச் சாதனத்தில் சேமிக்கப்படும். பிறந்த தேதி விவரம் மட்டுமே; சரிபார்க்கப்பட்ட வயதுச் சான்றல்ல.","මෙම උපාංගයේ සුරැකේ. උපන් දිනය පැතිකඩ තොරතුරක් පමණි; තහවුරු කළ වයස් සාක්ෂියක් නොවේ."}},
 {"finishSetup",new[]{"COMPLETE SETUP","அமைப்பை முடிக்கவும்","සැකසීම අවසන් කරන්න"}},
 {"signingIn",new[]{"Signing in securely...","பாதுகாப்பாக உள்நுழைகிறது...","ආරක්ෂිතව පිවිසෙමින්..."}},
 {"googleUnavailable",new[]{"Google sign-in is not available in this build. You can continue as Guest.","இந்தப் பதிப்பில் Google உள்நுழைவு கிடைக்கவில்லை. விருந்தினராகத் தொடரலாம்.","මෙම අනුවාදයේ Google පිවිසුම නොමැත. අමුත්තෙකු ලෙස ඉදිරියට යා හැක."}},
 {"facebookUnavailable",new[]{"Facebook sign-in is not available in this build. You can continue as Guest.","இந்தப் பதிப்பில் Facebook உள்நுழைவு கிடைக்கவில்லை. விருந்தினராகத் தொடரலாம்.","මෙම අනුවාදයේ Facebook පිවිසුම නොමැත. අමුත්තෙකු ලෙස ඉදිරියට යා හැක."}},
 {"authFailed",new[]{"Sign-in could not be completed. Please try again or continue as Guest.","உள்நுழைவை முடிக்க முடியவில்லை. மீண்டும் முயற்சிக்கவும் அல்லது விருந்தினராகத் தொடரவும்.","පිවිසීම අවසන් කළ නොහැකි විය. නැවත උත්සාහ කරන්න හෝ අමුත්තෙකු ලෙස ඉදිරියට යන්න."}},
 {"authCanceled",new[]{"Sign-in canceled.","உள்நுழைவு ரத்துசெய்யப்பட்டது.","පිවිසීම අවලංගු කරන ලදී."}},
 {"manageAccount",new[]{"CHANGE ACCOUNT","கணக்கை மாற்று","ගිණුම වෙනස් කරන්න"}},
 {"welcome",new[]{"Welcome, ","வரவேற்கிறோம், ","සාදරයෙන් පිළිගනිමු, "}},
 {"adventureUnavailable",new[]{"The adventure level is not available yet.","விளையாட்டுப் பகுதி இன்னும் கிடைக்கவில்லை.","ක්‍රීඩා මට්ටම තවමත් ලබා ගත නොහැක."}},
 {"loading",new[]{"ENTERING THE JUNGLE...","காட்டிற்குள் செல்கிறோம்...","වනාන්තරයට පිවිසෙමින්..."}},
 {"stepAccount",new[]{"ACCOUNT","கணக்கு","ගිණුම"}},
 {"stepName",new[]{"NAME","பெயர்","නම"}},
 {"stepAge",new[]{"AGE","வயது","වයස"}}
 ,{"guestIdTitle",new[]{"CREATE YOUR GUEST ID","உங்கள் விருந்தினர் ID","ඔබේ අමුත්තාගේ ID"}}
 ,{"guestIdPrompt",new[]{"Choose your player ID","உங்கள் வீரர் ID-ஐ உள்ளிடவும்","ඔබේ ක්‍රීඩක ID ඇතුළත් කරන්න"}}
 ,{"guestIdHint",new[]{"Your player ID...","உங்கள் வீரர் ID...","ඔබේ ක්‍රීඩක ID..."}}
 ,{"guestIdPrivacy",new[]{"Your profile and progress are saved on this device.","உங்கள் விவரமும் முன்னேற்றமும் இந்தச் சாதனத்தில் சேமிக்கப்படும்.","ඔබේ පැතිකඩ සහ ප්‍රගතිය මෙම උපාංගයේ සුරැකේ."}}
 ,{"guestIdError",new[]{"Use 3–20 letters or numbers. _ and - are allowed.","3–20 எழுத்துகள் அல்லது எண்களை உள்ளிடவும். _ மற்றும் - பயன்படுத்தலாம்.","අකුරු හෝ ඉලක්කම් 3–20ක් ඇතුළත් කරන්න. _ සහ - භාවිත කළ හැක."}}
 ,{"underage",new[]{"You must be at least 15 years old to play.","விளையாட குறைந்தது 15 வயது இருக்க வேண்டும்.","ක්‍රීඩා කිරීමට අවම වශයෙන් වයස අවුරුදු 15ක් විය යුතුය."}}
 };
 public string Translate(string key) { return phrases.TryGetValue(key,out var p)?p[Mathf.Clamp(ui?ui.language:0,0,2)]:key; }
 public string ExtraCharacters() => string.Join("",phrases.Values.SelectMany(v=>v));
 public void Initialize(){
  if(Initialized)return;Initialized=true;baseYear=DateTime.Today.Year;
  CreateGuestIdPage();
  Bind("GuestAccountButton",ChooseGuest);Bind("GoogleAccountButton",()=>ChooseSocial("Google"));Bind("FacebookAccountButton",()=>ChooseSocial("Facebook"));
  Bind("CancelSocialSignIn",CancelSignIn);Bind("AccountExitButton",()=>ui.Show("Exit"));
  Bind("AgeBackButton",()=>ui.Show("Profile"));Bind("AgeCompleteButton",CompleteDateOfBirth);Bind("ManageAccountButton",ChangeAccount);
  foreach(var d in new[]{accountLanguage,ageLanguage})d.onValueChanged.AddListener(ui.SetLanguage);
  ui.nickname.onValueChanged.AddListener(v=>{if(!string.IsNullOrEmpty(nameError)){nameError="";RefreshVisibleText();}});
  day.onValueChanged.AddListener(v=>DateChanged());month.onValueChanged.AddListener(v=>DateChanged());year.onValueChanged.AddListener(v=>DateChanged());
  RefreshDateOptions();ResumeSavedAccount();
 }
 void Bind(string n,UnityEngine.Events.UnityAction a){var b=ui.Find<UnityEngine.UI.Button>(n);if(b)b.onClick.AddListener(a);}
 string ProfileKey(string provider,string identity){
  using(var sha=SHA256.Create()){var bytes=sha.ComputeHash(Encoding.UTF8.GetBytes(provider+"|"+identity));return "AM.Account.Profile."+BitConverter.ToString(bytes).Replace("-","").Substring(0,24);}
 }
 public string CurrentProfilePrefix => scope;
 public void ResumeSavedAccount(){
  CancelPending();IsOnboarded=false;CurrentProvider=null;CurrentIdentity=null;scope="";
  string provider=PlayerPrefs.GetString("AM.Account.ActiveProvider","");
  if(provider=="Guest" && PlayerPrefs.GetInt("AM.Account.GuestCustomId",0)==1){string identity=PlayerPrefs.GetString("AM.Account.GuestId","");if(IsValidGuestId(identity)){AcceptIdentity("Guest",identity,true);return;}}
  ui.Show("Account");
  if((provider=="Google"||provider=="Facebook")&&social&&social.IsAvailable(provider))ChooseSocial(provider,true);
 }
 public void ChooseGuest(){
  CancelPending();if(social)social.SignOut();accountError="";
  IsOnboarded=false;CurrentProvider=null;CurrentIdentity=null;scope="";guestIdError="";
  guestIdInput.SetTextWithoutNotify(PlayerPrefs.GetInt("AM.Account.GuestCustomId",0)==1?PlayerPrefs.GetString("AM.Account.GuestId",""):"");
  ui.Show("GuestId");
 }
 public static bool IsValidGuestId(string value){
  if(string.IsNullOrEmpty(value)||value.Length<3||value.Length>20)return false;
  return value.All(c=>(c>='A'&&c<='Z')||(c>='a'&&c<='z')||(c>='0'&&c<='9')||c=='_'||c=='-');
 }
 public void SubmitGuestId(){
  var id=guestIdInput?guestIdInput.text.Trim():"";
  if(!IsValidGuestId(id)){guestIdError="guestIdError";RefreshVisibleText();return;}
  id=id.ToLowerInvariant();PlayerPrefs.SetString("AM.Account.GuestId",id);PlayerPrefs.SetInt("AM.Account.GuestCustomId",1);
  guestIdError="";AcceptIdentity("Guest",id,false,true);
 }
 void CreateGuestIdPage(){
  guestIdPage=Instantiate(ui.profile,ui.profile.transform.parent,false);guestIdPage.name="GuestId";
  var input=guestIdPage.GetComponentInChildren<TMP_InputField>(true);guestIdInput=input;input.name="GuestIdInput";input.characterLimit=20;
  input.contentType=TMP_InputField.ContentType.Standard;input.SetTextWithoutNotify("");input.onValueChanged.RemoveAllListeners();
  input.onValueChanged.AddListener(v=>{if(!string.IsNullOrEmpty(guestIdError)){guestIdError="";RefreshVisibleText();}});
  var transforms=guestIdPage.GetComponentsInChildren<Transform>(true);
  foreach(var t in transforms){
   if(t.name=="A_nameTitle")t.name="A_guestIdTitle";
   else if(t.name=="A_namePrompt")t.name="A_guestIdPrompt";
   else if(t.name=="A_nameHint")t.name="A_guestIdHint";
   else if(t.name=="A_namePrivacy")t.name="A_guestIdPrivacy";
   else if(t.name=="ProfileBack")t.name="GuestIdBack";
   else if(t.name=="ProfileContinue")t.name="GuestIdContinue";
   else if(t.name=="PlayerId"||t.name=="ProfilePlayerId")t.gameObject.SetActive(false);
  }
  foreach(var d in guestIdPage.GetComponentsInChildren<TMP_Dropdown>(true))d.gameObject.SetActive(false);
  foreach(var b in guestIdPage.GetComponentsInChildren<UnityEngine.UI.Button>(true)){
   if(b.name=="GuestIdBack"){b.onClick.RemoveAllListeners();b.onClick.AddListener(()=>ui.Show("Account"));}
   if(b.name=="GuestIdContinue"){b.onClick.RemoveAllListeners();b.onClick.AddListener(SubmitGuestId);}
  }
  var original=ui.error;guestIdStatus=guestIdPage.GetComponentsInChildren<TMP_Text>(true).FirstOrDefault(t=>t.name==original.name);
  guestIdPage.SetActive(false);
 }
 async void ChooseSocial(string provider,bool restore=false){
  if(Busy)return;
  if(!social||!social.IsAvailable(provider)){accountError=provider=="Google"?"googleUnavailable":"facebookUnavailable";ui.Show("Account");RefreshVisibleText();return;}
  CancelPending();signIn=new CancellationTokenSource(TimeSpan.FromMinutes(3));var token=signIn.Token;Busy=true;accountError="";RefreshVisibleText();
  try{
   string id=await social.SignInAsync(provider,token,restore);
   if(!this||token.IsCancellationRequested)return;
   if(string.IsNullOrEmpty(id)){accountError=restore?"":"authCanceled";return;}
   if(!social.IsAuthorized||social.CurrentProvider!=provider||social.CurrentUserId!=id)throw new InvalidOperationException("UnverifiedIdentity");
   AcceptIdentity(provider,id,restore);
  }catch(OperationCanceledException){if(this)accountError="authCanceled";}
  catch(Exception){if(this)accountError="authFailed";}
  finally{if(this){Busy=false;RefreshVisibleText();}}
 }
 void AcceptIdentity(string provider,string identity,bool restoring=false,bool requireProfile=false){
  CurrentProvider=provider;CurrentIdentity=identity;scope=ProfileKey(provider,identity);
  PlayerPrefs.SetString("AM.Account.ActiveProvider",provider);
  string id=PlayerPrefs.GetString(scope+".PlayerId","");
  if(string.IsNullOrEmpty(id)){id=provider=="Guest"?identity:"AM-"+scope.Substring(scope.Length-12).ToUpperInvariant();PlayerPrefs.SetString(scope+".PlayerId",id);}
  ui.playerId=id;PlayerPrefs.SetString("AM.Royal.PlayerId",id);
  string stored=PlayerPrefs.GetString(scope+".Name","");
  ui.nickname.SetTextWithoutNotify(stored);
  string dob=PlayerPrefs.GetString(scope+".BirthDate","");SetDateFromStorage(dob);
  DateTime date;int years;bool dateValid=TryDate(out date,out years);
  IsOnboarded=PlayerPrefs.GetInt(scope+".Complete",0)==1&&IsValidName(stored)&&dateValid&&years>=MinimumAge&&!requireProfile;
  if(IsOnboarded){SyncProfile(stored,date,years);ui.Show(restoring?"PlayOptions":"Home");}
  else ui.Show(!requireProfile&&PlayerPrefs.GetInt(scope+".NameComplete",0)==1&&IsValidName(stored)?"AgeSetup":"Profile");
  PlayerPrefs.Save();RefreshVisibleText();
 }
 public static bool IsValidName(string value){
  if(value==null)return false;string n=value.Trim();
  return n.Length>=2&&n.Length<=24&&n.Any(char.IsLetterOrDigit)&&n.All(c=>char.IsLetterOrDigit(c)||c==' '||c=='_'||c=='-'||c=='\u200C'||c=='\u200D'||CharUnicodeInfo.GetUnicodeCategory(c)==UnicodeCategory.NonSpacingMark||CharUnicodeInfo.GetUnicodeCategory(c)==UnicodeCategory.SpacingCombiningMark);
 }
 public void SubmitName(){
  if(string.IsNullOrEmpty(scope)){ui.Show("Account");return;}
  if(!IsValidName(ui.nickname.text)){nameError="nameError";RefreshVisibleText();return;}
  PlayerPrefs.SetString(scope+".Name",ui.nickname.text.Trim());PlayerPrefs.SetInt(scope+".NameComplete",1);PlayerPrefs.Save();nameError="";ageError="";ui.Show("AgeSetup");
 }
 public void BackFromName(){CancelPending();ui.Show(CurrentProvider=="Guest"?"GuestId":"Account");}
 public string GuardScreen(string requested){
  if(requested!="Home" && requested!="PlayOptions" && requested!="NewGameConfirm" && requested!="Guide" && requested!="Settings" && requested!="Characters" && requested!="Preview")return requested;
  if(IsOnboarded)return requested;
  if(string.IsNullOrEmpty(scope))return guestIdPage && guestIdPage.activeSelf?"GuestId":"Account";
  return PlayerPrefs.GetInt(scope+".NameComplete",0)==1?"AgeSetup":"Profile";
 }
 public static int CalculateAge(DateTime birth,DateTime today){int a=today.Year-birth.Year;if(birth.Date>today.Date.AddYears(-a))a--;return a;}
 public bool TryDate(out DateTime birth,out int ageValue){
  birth=default;ageValue=0;
  if(day.value<=0||month.value<=0||year.value<=0)return false;
  try{birth=new DateTime(baseYear-year.value+1,month.value,day.value);}catch(ArgumentOutOfRangeException){return false;}
  ageValue=CalculateAge(birth,DateTime.Today);return birth<=DateTime.Today&&ageValue>=1&&ageValue<=120;
 }
 void SetDateFromStorage(string iso){
  int d=0,m=0,y=0;
  if(DateTime.TryParseExact(iso,"yyyy-MM-dd",CultureInfo.InvariantCulture,DateTimeStyles.None,out var birth)){d=birth.Day;m=birth.Month;y=baseYear-birth.Year+1;}
  RefreshDateOptions(d,m,y);
 }
 public void SelectDate(int d,int m,int y){RefreshDateOptions(d,m,baseYear-y+1);DateChanged();}
 void DateChanged(){if(refreshingDate)return;RefreshDateOptions();ageError="";RefreshVisibleText();}
 void RefreshDateOptions(int? chosenDay=null,int? chosenMonth=null,int? chosenYear=null){
  if(!day||!month||!year)return;refreshingDate=true;if(baseYear==0)baseYear=DateTime.Today.Year;
  int d=chosenDay??day.value,m=chosenMonth??month.value,y=chosenYear??year.value;
  CultureInfo culture;try{culture=CultureInfo.GetCultureInfo(ui.language==1?"ta-IN":ui.language==2?"si-LK":"en-US");}catch(CultureNotFoundException){culture=CultureInfo.InvariantCulture;}
  var months=new List<string>{Translate("month")};for(int i=1;i<=12;i++)months.Add(culture.DateTimeFormat.GetAbbreviatedMonthName(i));
  month.ClearOptions();month.AddOptions(months);month.SetValueWithoutNotify(Mathf.Clamp(m,0,12));month.RefreshShownValue();
  var years=new List<string>{Translate("year")};for(int i=0;i<=120;i++)years.Add((baseYear-i).ToString());year.ClearOptions();year.AddOptions(years);year.SetValueWithoutNotify(Mathf.Clamp(y,0,121));year.RefreshShownValue();
  int max=m>0&&y>0?DateTime.DaysInMonth(baseYear-Mathf.Clamp(y,1,121)+1,Mathf.Clamp(m,1,12)):31;
  var days=new List<string>{Translate("day")};for(int i=1;i<=max;i++)days.Add(i.ToString("00"));day.ClearOptions();day.AddOptions(days);day.SetValueWithoutNotify(Mathf.Clamp(d,0,max));day.RefreshShownValue();
  refreshingDate=false;
 }
 public void CompleteDateOfBirth(){
  if(string.IsNullOrEmpty(scope)||!IsValidName(PlayerPrefs.GetString(scope+".Name",""))){ui.Show("Profile");return;}
  if(!TryDate(out var birth,out var ageValue)){ageError="dobError";RefreshVisibleText();return;}
  if(ageValue<MinimumAge){PlayerPrefs.SetString(scope+".BirthDate",birth.ToString("yyyy-MM-dd",CultureInfo.InvariantCulture));PlayerPrefs.SetInt(scope+".Complete",0);PlayerPrefs.Save();IsOnboarded=false;ageError="underage";RefreshVisibleText();return;}
  string name=PlayerPrefs.GetString(scope+".Name","");PlayerPrefs.SetString(scope+".BirthDate",birth.ToString("yyyy-MM-dd",CultureInfo.InvariantCulture));PlayerPrefs.SetInt(scope+".Complete",1);SyncProfile(name,birth,ageValue);PlayerPrefs.Save();
  IsOnboarded=true;nameError=ageError=homeError="";ui.journey=false;ui.Show("Home");
 }
 void SyncProfile(string name,DateTime birth,int ageValue){
  PlayerPrefs.SetString("AM.Royal.Nickname",name);PlayerPrefs.SetInt("AM.Royal.Age",ageValue);PlayerPrefs.SetString("AM.Royal.BirthDate",birth.ToString("yyyy-MM-dd",CultureInfo.InvariantCulture));ui.nickname.SetTextWithoutNotify(name);ui.age.SetTextWithoutNotify(ageValue.ToString());
 }
 public void ChangeAccount(){
  CancelPending();if(social)social.SignOut();IsOnboarded=false;CurrentProvider=CurrentIdentity=null;scope="";accountError=nameError=ageError=homeError="";PlayerPrefs.DeleteKey("AM.Account.ActiveProvider");PlayerPrefs.Save();ui.Show("Account");
 }
 public void CancelSignIn(){CancelPending();accountError="authCanceled";RefreshVisibleText();}
 void CancelPending(){if(signIn!=null){signIn.Cancel();signIn.Dispose();signIn=null;}Busy=false;}
 public void Play(){
  homeError="";
  if(!IsOnboarded){ui.Show(GuardScreen("Home"));return;}
  var playMenu=GetComponent<RoyalPlayMenu>();if(playMenu){playMenu.Open();return;}
  if(string.IsNullOrWhiteSpace(ui.gameplayScene)||!UnityEngine.Application.CanStreamedLevelBeLoaded(ui.gameplayScene)){homeError="adventureUnavailable";RefreshVisibleText();return;}
  ui.LoadAdventureDirectly();
 }
 public void ReportAdventureUnavailable(){var playMenu=GetComponent<RoyalPlayMenu>();if(playMenu){playMenu.HandleLoadFailed();return;}homeError="adventureUnavailable";ui.Show("Home");RefreshVisibleText();}
 readonly List<GameObject> hiddenDuringLoading = new List<GameObject>();
 bool showingAdventureLoading;
 void HideDuringLoading(GameObject target){
  if(!target || !target.activeSelf || target==loadingPage || loadingPage.transform.IsChildOf(target.transform))return;
  hiddenDuringLoading.Add(target);target.SetActive(false);
 }
 public void SetLoading(bool active){
  if(!loadingPage)return;
  if(active){
   if(!showingAdventureLoading){
    showingAdventureLoading=true;hiddenDuringLoading.Clear();
    var menu=GetComponent<RoyalPlayMenu>();
    if(menu){HideDuringLoading(menu.page);HideDuringLoading(menu.newGameConfirmation);}
    if(ui){
     HideDuringLoading(ui.home);HideDuringLoading(ui.profile);HideDuringLoading(ui.characters);
     HideDuringLoading(ui.guide);HideDuringLoading(ui.settings);HideDuringLoading(ui.demo);HideDuringLoading(ui.hud);
     var exit=ui.Find<RectTransform>("Exit");if(exit)HideDuringLoading(exit.gameObject);
    }
    HideDuringLoading(accountPage);HideDuringLoading(agePage);HideDuringLoading(guestIdPage);
    var style=GetComponent<ReferenceUIStyle>();
    if(style){if(style.logo)HideDuringLoading(style.logo.gameObject);if(style.subtitle)HideDuringLoading(style.subtitle.gameObject);if(style.progress)HideDuringLoading(style.progress.gameObject);}
   }
   var loadingLogo=loadingPage.transform.Find("LoadingLogo");if(loadingLogo)loadingLogo.gameObject.SetActive(false);
   var label=loadingPage.transform.Find("A_loading") as RectTransform;if(label)label.anchoredPosition=Vector2.zero;
   loadingPage.transform.SetAsLastSibling();loadingPage.SetActive(true);
  }else{
   loadingPage.SetActive(false);
   foreach(var target in hiddenDuringLoading)if(target)target.SetActive(true);
   hiddenDuringLoading.Clear();showingAdventureLoading=false;
  }
 }
 public void RefreshVisibleText(){
  if(!ui)return;
  if(lastLocale!=ui.language){lastLocale=ui.language;RefreshDateOptions();}
  if(accountLanguage){accountLanguage.SetValueWithoutNotify(ui.language);accountLanguage.RefreshShownValue();}
  if(ageLanguage){ageLanguage.SetValueWithoutNotify(ui.language);ageLanguage.RefreshShownValue();}
  foreach(var t in GetComponentsInChildren<TMP_Text>(true))if(t.name.StartsWith("A_"))t.text=Translate(t.name.Substring(2));
  if(accountStatus){accountStatus.text=Busy?Translate("signingIn"):string.IsNullOrEmpty(accountError)?Translate("guestNote"):Translate(accountError);accountStatus.color=Busy||string.IsNullOrEmpty(accountError)?new Color(.23f,.13f,.045f):new Color(.46f,.04f,.02f);}
  if(nameStatus)nameStatus.text=string.IsNullOrEmpty(nameError)?"":Translate(nameError);
  if(guestIdStatus)guestIdStatus.text=string.IsNullOrEmpty(guestIdError)?"":Translate(guestIdError);
  if(ageStatus)ageStatus.text=string.IsNullOrEmpty(ageError)?"":Translate(ageError);
  if(computedAge)computedAge.text=TryDate(out var birth,out var a)?string.Format(Translate("ageResult"),a):"";
  if(ageId)ageId.text=ui.T("id")+ui.playerId;
  if(homeStatus)homeStatus.text=string.IsNullOrEmpty(homeError)?"":Translate(homeError);
  if(accountSummary){accountSummary.text=Translate("welcome")+PlayerPrefs.GetString("AM.Royal.Nickname","");accountSummary.gameObject.SetActive(ui.currentScreen=="Home"&&IsOnboarded);}
  if(googleButton)googleButton.interactable=!Busy;if(facebookButton)facebookButton.interactable=!Busy;if(guestButton)guestButton.interactable=!Busy;if(cancelSignInButton)cancelSignInButton.gameObject.SetActive(Busy);
  var exit=ui.Find<UnityEngine.UI.Button>("AccountExitButton");if(exit)exit.gameObject.SetActive(!Busy);
  StyleForScreen();
 }
 public void StyleForScreen(){
  if(!ui)return;
  var style=GetComponent<ReferenceUIStyle>();
  var manuscript=ui.Find<RectTransform>("Manuscript");
  bool name=ui.currentScreen=="Profile"||ui.currentScreen=="GuestId";
  if(manuscript){manuscript.anchoredPosition=new Vector2(0,name?-45:-115);manuscript.sizeDelta=new Vector2(1290,name?560:730);}
  var paper=ui.Find<UnityEngine.UI.Image>("PalmLeafManuscript");if(paper)paper.rectTransform.sizeDelta=new Vector2(1290,name?560:730);
  var shadow=ui.Find<UnityEngine.UI.Image>("ManuscriptShadow");if(shadow)shadow.rectTransform.sizeDelta=new Vector2(1310,name?578:748);
  if(style&&style.progress){
   style.progress.anchoredPosition=new Vector2(0,name?-385:-510);
   bool setup=ui.currentScreen=="Account"||ui.currentScreen=="GuestId"||ui.currentScreen=="Profile"||ui.currentScreen=="AgeSetup";style.progress.gameObject.SetActive(setup);int step=ui.currentScreen=="Account"||ui.currentScreen=="GuestId"?0:ui.currentScreen=="Profile"?1:2;
   string[] keys={"stepAccount","stepName","stepAge"};
   for(int i=0;i<3;i++){var t=style.progress.Find("Step"+i).GetComponent<TMP_Text>();t.text=(i+1)+"  "+Translate(keys[i]);t.color=i<=step?new Color(1,.78f,.36f):new Color(.65f,.62f,.52f);}
  }
  // The fixed-size frame leaves visible vertical lines on wide screens; use the full-screen artwork without it.
  var frame=ui.Find<RectTransform>("ReferenceGoldFrame");if(frame)frame.gameObject.SetActive(false);
 }
 void OnDestroy(){CancelPending();}
}
}

