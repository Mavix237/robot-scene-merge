using UnityEngine;
using UnityEngine.Networking;
using System.Collections;
using System.Text;
using Newtonsoft.Json;
using TMPro;

public class NPCConversation : MonoBehaviour
{
    public static NPCConversation Instance { get; private set; }

    string apiKey = "";
    AudioSource audioSource;
    AudioClip recording;
    bool isRecording = false;
    public bool isSpeaking = false;

    public TMP_Text statusText;

    [Header("Intro")]
    [TextArea]
    public string introLine = "This isn't my world. I don't know how I got here. My power cell must have scattered when I landed. If I don't find it... I'm stuck here forever.";
    public float introDelay = 2f;

    [System.Serializable] class WhisperResponse { public string text; }
    [System.Serializable] class ChatRequest { public string model; public ChatMessage[] messages; }
    [System.Serializable] class ChatMessage { public string role; public string content; }
    [System.Serializable] class ChatResponse { public ChatChoice[] choices; }
    [System.Serializable] class ChatChoice { public ChatMessage message; }
    [System.Serializable] class TTSRequest { public string model; public string voice; public string input; }

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    void Start()
    {
        audioSource = GetComponent<AudioSource>();
        SetStatus("Hold A to talk");
        StartCoroutine(PlayIntro());
    }

    void Update()
    {
        bool aButton = OVRInput.Get(OVRInput.Button.One);
        if (aButton && !isRecording && !isSpeaking) StartRecording();
        if (!aButton && isRecording) StopAndProcess();
    }

    IEnumerator PlayIntro()
    {
        yield return new WaitForSeconds(introDelay);
        if (!string.IsNullOrEmpty(introLine))
        {
            if (DialogueDisplay.Instance != null) DialogueDisplay.Instance.Show(introLine);
            yield return StartCoroutine(Speak(introLine));
        }
        SetStatus("Hold A to talk");
    }

    void SetStatus(string msg)
    {
        Debug.Log(msg);
        if (statusText != null) statusText.text = msg;
    }

    void StartRecording()
    {
        isRecording = true;
        SetStatus("Listening...");
        recording = Microphone.Start(null, false, 10, 16000);
    }

    void StopAndProcess()
    {
        if (!isRecording) return;
        isRecording = false;
        Microphone.End(null);
        SetStatus("Thinking...");
        StartCoroutine(Pipeline());
    }

    IEnumerator Pipeline()
    {
        string userText = "";
        yield return StartCoroutine(Transcribe(recording, result => userText = result));

        SetStatus("You said: " + userText);
        yield return new WaitForSeconds(1f);

        string npcReply = "";
        yield return StartCoroutine(Chat(userText, result => npcReply = result));

        if (DialogueDisplay.Instance != null) DialogueDisplay.Instance.Show(npcReply);
        yield return StartCoroutine(Speak(npcReply));
        SetStatus("Hold A to talk");
    }

    public void ReactToItem(DebrisItem item)
    {
        if (isSpeaking) return;

        if (!string.IsNullOrEmpty(item.inspectionReaction))
        {
            if (DialogueDisplay.Instance != null) DialogueDisplay.Instance.Show(item.inspectionReaction);
            StartCoroutine(Speak(item.inspectionReaction));
        }
        else
            StartCoroutine(ReactViaGPT(item));
    }

    IEnumerator ReactViaGPT(DebrisItem item)
    {
        string prompt = item.isCorrectItem
            ? $"The human just found the {item.itemType}! React with relief and excitement in under 2 sentences."
            : $"The human just picked up a {item.itemType}. That's not what you need. React with gentle disappointment in under 2 sentences.";

        string reply = "";
        yield return StartCoroutine(Chat(prompt, result => reply = result));
        if (DialogueDisplay.Instance != null) DialogueDisplay.Instance.Show(reply);
        yield return StartCoroutine(Speak(reply));
        SetStatus("Hold A to talk");
    }

    public void OnPhaseChanged(GameManager.GamePhase newPhase)
    {
        if (isSpeaking) return;

        string line = newPhase switch
        {
            GameManager.GamePhase.Phase2_VRExploration => "You found it! Now follow me through the portal.",
            GameManager.GamePhase.Phase3_WeaponSearch  => "We need to find the laser shooter. It has to be here somewhere.",
            GameManager.GamePhase.Phase4_Combat        => "They're everywhere. Please — use the shooter. I believe in you.",
            GameManager.GamePhase.Phase5_Victory       => "We did it. I won't forget you.",
            _ => ""
        };

        if (!string.IsNullOrEmpty(line))
        {
            if (DialogueDisplay.Instance != null) DialogueDisplay.Instance.Show(line);
            StartCoroutine(Speak(line));
        }
    }

    string GetSystemPrompt()
    {
        string phase = GameManager.Instance != null
            ? GameManager.Instance.currentPhase.ToString()
            : "Phase1_BatterySearch";

        string base_ = "You are OuO, a small robot accidentally stranded in the human world. " +
                       "You are scared but warming up to this human who is helping you. " +
                       "Keep all replies under 2 sentences. Never break character. " +
                       "Speak with quiet emotion — not dramatic, just genuinely feeling things.";

        string extra = phase switch
        {
            "Phase1_BatterySearch" => " You desperately need a battery to power up. You are anxious but hopeful.",
            "Phase2_VRExploration" => " You are showing the human your home world. You feel proud but vulnerable.",
            "Phase3_WeaponSearch"  => " Aliens have invaded your home. You need the human to find a laser shooter. You are urgent and focused.",
            "Phase4_Combat"        => " The human is fighting aliens. You are scared but cheering them on.",
            "Phase5_Victory"       => " The aliens are gone. You are overwhelmed with gratitude. This is your farewell.",
            _ => ""
        };

        return base_ + extra;
    }

    IEnumerator Transcribe(AudioClip clip, System.Action<string> callback)
    {
        byte[] wav = WavUtility.FromAudioClip(clip);
        WWWForm form = new WWWForm();
        form.AddBinaryData("file", wav, "audio.wav", "audio/wav");
        form.AddField("model", "whisper-1");

        var req = UnityWebRequest.Post("https://api.openai.com/v1/audio/transcriptions", form);
        req.SetRequestHeader("Authorization", "Bearer " + apiKey);
        yield return req.SendWebRequest();

        if (req.result != UnityWebRequest.Result.Success)
        {
            SetStatus("STT Error: " + req.downloadHandler.text);
            callback("");
            yield break;
        }

        var res = JsonConvert.DeserializeObject<WhisperResponse>(req.downloadHandler.text);
        callback(res.text);
    }

    IEnumerator Chat(string userMessage, System.Action<string> callback)
    {
        var body = new ChatRequest
        {
            model = "gpt-4o-mini",
            messages = new ChatMessage[]
            {
                new ChatMessage { role = "system", content = GetSystemPrompt() },
                new ChatMessage { role = "user",   content = userMessage }
            }
        };

        string json = JsonConvert.SerializeObject(body);
        var req = new UnityWebRequest("https://api.openai.com/v1/chat/completions", "POST");
        req.uploadHandler   = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json));
        req.downloadHandler = new DownloadHandlerBuffer();
        req.SetRequestHeader("Content-Type",  "application/json");
        req.SetRequestHeader("Authorization", "Bearer " + apiKey);
        yield return req.SendWebRequest();

        if (req.result != UnityWebRequest.Result.Success)
        {
            SetStatus("Chat Error: " + req.downloadHandler.text);
            callback("");
            yield break;
        }

        var res = JsonConvert.DeserializeObject<ChatResponse>(req.downloadHandler.text);
        callback(res.choices[0].message.content);
    }

    IEnumerator Speak(string text)
    {
        isSpeaking = true;

        var body = new TTSRequest { model = "tts-1", voice = "echo", input = text };
        string json = JsonConvert.SerializeObject(body);

        var req = new UnityWebRequest("https://api.openai.com/v1/audio/speech", "POST");
        req.uploadHandler   = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json));
        req.downloadHandler = new DownloadHandlerAudioClip("output.mp3", AudioType.MPEG);
        req.SetRequestHeader("Content-Type",  "application/json");
        req.SetRequestHeader("Authorization", "Bearer " + apiKey);
        yield return req.SendWebRequest();

        if (req.result != UnityWebRequest.Result.Success)
        {
            SetStatus("TTS Error: " + req.error);
            isSpeaking = false;
            yield break;
        }

        audioSource.clip = DownloadHandlerAudioClip.GetContent(req);
        audioSource.Play();

        yield return new WaitWhile(() => audioSource.isPlaying);
        isSpeaking = false;
    }
}
