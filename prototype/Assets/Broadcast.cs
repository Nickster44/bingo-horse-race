using UnityEngine;
using System.Collections;

public sealed class Broadcast : MonoBehaviour
{
    readonly Demo demo = new Demo();
    Race race => demo.Race;
    Transform stripe;
    readonly Transform[] runners = new Transform[5];
    Pack pack => demo.Pack;
    readonly Color[] silks = {new Color(.85f,.12f,.16f),new Color(.05f,.4f,.97f),
        new Color(1,.72f,.04f),new Color(.08f,.73f,.44f),new Color(.65f,.27f,.93f)};
    Camera view;
    CameraDirector director;

    string capture;
    FrameProbe probe;
    bool low;

    void Preset(bool reduced, bool fullscreen)
    {
        low = reduced;
        Application.targetFrameRate = low ? 30 : 60;
        Screen.SetResolution(low ? 1280 : 1920,low ? 720 : 1080,
            fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
    }

    void Update()
    {
        if(capture!=null || probe!=null) return;
        if(Input.GetKeyDown(KeyCode.Escape)) Application.Quit();
        if(Input.GetKeyDown(KeyCode.F1)) Preset(false,Screen.fullScreen);
        if(Input.GetKeyDown(KeyCode.F2)) Preset(true,Screen.fullScreen);
        if(Input.GetKeyDown(KeyCode.F11)) Preset(low,!Screen.fullScreen);
        if(Input.GetKeyDown(KeyCode.R))
        {
            demo.Reset(race.Id+1);
            stripe.gameObject.SetActive(false);
            previousBall = -1;
            Advance();
        }
    }
    const float Half = 80 + Mathf.PI*22;

    // Unit-speed straight and semicircle, mirrored through the origin for the far half.
    public static Vector3 Track(float s, float lane = 0)
    {
        s = Mathf.Repeat(s, 2*Half);
        float sign = s < Half ? 1 : -1;
        s %= Half;
        float r = 22+lane;
        float a = (s-80)/22;
        return sign*(s < 80 ? new Vector3(s-40,0,-r) :
            new Vector3(40+r*Mathf.Sin(a),0,-r*Mathf.Cos(a)));
    }

    static Transform Part(Transform parent, Vector3 pos, Vector3 scale, Color color, bool round=false)
    {
        var obj = GameObject.CreatePrimitive(round ? PrimitiveType.Sphere : PrimitiveType.Cube);
        Destroy(obj.GetComponent<Collider>());
        obj.transform.SetParent(parent,false);
        obj.transform.localPosition = pos;
        obj.transform.localScale = scale;
        obj.GetComponent<Renderer>().sharedMaterial = new Material(Resources.Load<Shader>("Clay")) { color = color };
        return obj.transform;
    }

    void Start()
    {
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = 60;
        Time.fixedDeltaTime = 1f/Pack.Hz;
        var args = System.Environment.GetCommandLineArgs();
        int index = System.Array.IndexOf(args,"-raceCapture");
        if (index >= 0) capture = args[index+1];
        view = new GameObject("Tracking").AddComponent<Camera>();
        view.orthographic = true;
        director = new CameraDirector(view);
        Part(null,Vector3.down*.15f,new Vector3(200,.2f,140),new Color(.24f,.48f,.28f));
        for(int j=0;j<200;j++)
        {
            float s = j*Half/100;
            var rot = Quaternion.LookRotation(Track(s+.1f)-Track(s-.1f));
            Part(null,Track(s),new Vector3(11,.06f,2.1f),new Color(.75f,.54f,.35f)).rotation = rot;
            Part(null,Track(s,-5.5f)+Vector3.up*.75f,new Vector3(.1f,.15f,1.6f),Color.white).rotation = rot;
        }
        for(int i=0;i<5;i++)
        {
            var root = runners[i] = new GameObject(Race.Letters[i].ToString()).transform;
            Color coat = new Color(.32f,.16f,.09f);
            Part(root,new Vector3(0,1,0),new Vector3(.7f,.86f,2),coat,true);
            Part(root,new Vector3(0,1.38f,.74f),new Vector3(.45f,1,.55f),coat,true).localRotation = Quaternion.Euler(28,0,0);
            Part(root,new Vector3(0,1.7f,1.1f),new Vector3(.38f,.42f,.72f),coat,true);
            Part(root,new Vector3(0,1.53f,0),new Vector3(.6f,.8f,.65f),silks[i],true).localRotation = Quaternion.Euler(40,0,0);
            Part(root,new Vector3(0,1.94f,.34f),Vector3.one*.46f,silks[i],true);
            for(int k=0;k<4;k++)
                Part(root,new Vector3(k%2==0?.2f:-.2f,.52f,k<2?.62f:-.62f),new Vector3(.14f,1,.16f),coat);
        }
        stripe = new GameObject("Finish").transform;
        for(int k=0;k<40;k++)
            Part(stripe,new Vector3((k%2-.5f)*.24f,.05f,(k/2-9.5f)*.54f),
                new Vector3(.24f,.024f,.54f),(k+k/2)%2==0 ? navy : Color.white);
        stripe.gameObject.SetActive(false);
        CreateOverlay();
        if(capture!=null)
        {
            view.targetTexture = new RenderTexture(1280,720,24);
            StartCoroutine(Capture());
        }
        else
        {
            low = System.Array.IndexOf(args,"-raceLow")>=0;
            if(System.Array.IndexOf(args,"-raceBenchmark")>=0)
            {
                Application.targetFrameRate = low ? 30 : 60;
                probe = new FrameProbe(view,Application.targetFrameRate);
            }
            else Preset(low,System.Array.IndexOf(args,"-raceFullscreen")>=0);
            Advance();
        }
    }

    IEnumerator Capture()
    {
        yield return null;
        var tex = new Texture2D(1280,720,TextureFormat.RGB24,false);
        var check = new CameraCheck();
        bool clip = System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-raceClip")>=0;
        int frame = 0;
        while(race.Id<5 && pack.Tick<15000)
        {
            Advance();
            Present(1);
            check.Inspect(view,runners,demo,director.Current);
            int tick = pack.Tick;
            int delta = demo.Plan==null ? -10000 : tick-(int)System.Math.Ceiling(demo.Plan.WinnerTick);
            string name = null;
            if(race.Id==0)
            {
                if(tick==440 || tick==650 || tick==880 || tick==1261) name=tick.ToString();
                if(delta==-18 || delta==0 || delta==12) name="finish"+delta;
            }
            else if(delta==0) name="winner"+Race.Letters[race.Winner];
            bool saveClip = clip && race.Id==0 && tick%2==0 &&
                ((tick>=240 && tick<660) || (delta>=-210 && delta<90));
            if(name==null && !saveClip) continue;
            view.Render();
            RenderTexture.active = view.targetTexture;
            tex.ReadPixels(new Rect(0,0,1280,720),0,0);
            tex.Apply();
            RenderTexture.active = null;
            var bytes = tex.EncodeToPNG();
            if(name!=null) System.IO.File.WriteAllBytes(tick==880 ? capture :
                System.IO.Path.ChangeExtension(capture,name+".png"),bytes);
            if(saveClip) System.IO.File.WriteAllBytes(System.IO.Path.ChangeExtension(capture,$"clip{frame++:D4}.png"),bytes);
            if(tex.GetPixel(640,360).g < .02f) { Application.Quit(2); yield break; }
        }
        Application.Quit(check.Report() ? 0 : 3);
    }

    void FixedUpdate() { if(capture==null) Advance(); }

    void Advance()
    {
        var oldPlan = demo.Plan;
        demo.Advance();
        if(oldPlan==demo.Plan) return;
        var plan = demo.Plan;
        stripe.gameObject.SetActive(plan!=null);
        if(plan==null) return;
        stripe.position = Track((float)(plan.Gate%Pack.Lap));
        Debug.Log($"Demo {race.Id} seed 173 lock {plan.LockTick} winner {Race.Letters[plan.Winner]} gate {plan.Gate:F3} crossing ticks {plan.Crossing(0):F3} {plan.Crossing(1):F3} {plan.Crossing(2):F3} {plan.Crossing(3):F3} {plan.Crossing(4):F3}");
    }

    void LateUpdate()
    {
        if(capture==null)
            Present(System.Math.Clamp((Time.timeAsDouble-Time.fixedTimeAsDouble)/Time.fixedDeltaTime,0,1));
        probe?.Draw();
    }

    void Present(double alpha)
    {
        double mean = 0;
        for(int i=0;i<5;i++)
        {
            double distance = pack.Sample(i,alpha);
            mean += distance * .2;
            float d = (float)(distance % Pack.Lap);
            var root = runners[i];
            root.position = Track(d,2*(i-2));
            root.rotation = Quaternion.LookRotation(Track(d+.1f)-Track(d-.1f));
            float phase = (float)(distance % 7) * (2*Mathf.PI/7) + i;
            for(int k=0;k<4;k++)
                root.GetChild(5+k).localRotation = Quaternion.Euler(32*Mathf.Sin(phase+k*2),0,0);
        }
        float center = (float)(mean % Pack.Lap);
        Vector3 dir = (Track(center+1)-Track(center-1)).normalized;
        double time = pack.Tick-1+alpha;
        director.Frame(runners,center,dir,time,demo.Plan);
        UpdateOverlay(demo.Plan!=null && time>=demo.Plan.WinnerTick);
    }

    readonly TextMesh[] labels = new TextMesh[12];
    readonly Color navy = new Color(.045f,.105f,.19f);

    void CreateOverlay()
    {
        var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        for(int i=0;i<labels.Length;i++)
        {
            var panel = new GameObject("Panel").transform;
            panel.SetParent(view.transform,false);
            float width = i<5 ? 44 : i<10 ? 150 : i==10 ? 1320 : 356;
            float height = i<5 ? 44 : 62;
            Part(panel,Vector3.forward*.1f,new Vector3(width,height,.1f),i<5?silks[i]*.75f:i==11 ? new Color(.04f,.38f,.27f) : navy);
            var text = labels[i] = new GameObject("Letter").AddComponent<TextMesh>();
            text.transform.SetParent(panel,false);
            text.font = font;
            text.fontSize = 34;
            text.fontStyle = FontStyle.Bold;
            text.anchor = TextAnchor.MiddleCenter;
            text.characterSize = 10;
            if(i==10) text.transform.localPosition = Vector3.left*175;
            text.GetComponent<Renderer>().sharedMaterial = font.material;
            if(i<5) text.text = Race.Letters[i].ToString();
        }
    }

    void Place(int index, float x, float y)
    {
        float unit = 2*view.orthographicSize/720;
        var panel = labels[index].transform.parent;
        panel.localScale = Vector3.one*unit;
        panel.localPosition = new Vector3((x-640)*unit,(y-360)*unit,index==11 ? 1.8f : 2);
    }

    int previousBall = -1;
    bool previousCrossing;
    void UpdateOverlay(bool crossed)
    {
        for(int i=0;i<5;i++)
        {
            var p = view.WorldToViewportPoint(runners[i].position+Vector3.up*1.45f);
            Place(i,p.x*1280-48,p.y*720);
            Place(i+5,320+i*160,50);
        }
        Place(10,640,689);
        Place(11,1070,689);
        if(race.Last==previousBall && crossed==previousCrossing) return;
        previousCrossing = crossed;
        previousBall = race.Last;
        for(int i=0;i<5;i++) labels[i+5].text = Race.Letters[i]+"   "+race.Count(i)+"/5";
        labels[10].text = "DEMO     /     BINGO RACING                 BALL   "+Race.Letters[(race.Last-1)/15]+race.Last;
        labels[11].transform.parent.gameObject.SetActive(race.Winner>=0);
        if(race.Winner>=0) labels[11].text = crossed ? Race.Letters[race.Winner]+"   WINS!" : "CONFIRMED   "+Race.Letters[race.Winner];
    }
}
