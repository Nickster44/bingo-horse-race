using UnityEngine;
using System.Collections;

public sealed class Broadcast : MonoBehaviour
{
    readonly Demo demo = new Demo();
    Race race => demo.Race;
    Transform stripe;
    readonly Transform[] runners = new Transform[Race.Horses];
    Pack pack => demo.Pack;
    readonly Color[] silks = new Color[Race.Horses];
    public static float Lane(int i) => (i-7)*1.4f;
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
            Part(null,Track(s),new Vector3(22,.06f,2.35f),new Color(.75f,.54f,.35f)).rotation = rot;
            // Posts give low tracking shots a speed reference on the straights.
            if(j%3==0)
                Part(null,Track(s,-11)+Vector3.up*.37f,new Vector3(.11f,.76f,.11f),Color.white).rotation=rot;
            Part(null,Track(s,-11)+Vector3.up*.75f,new Vector3(.1f,.15f,1.65f),Color.white).rotation = rot;
        }
        for(int i=0;i<Race.Horses;i++)
        {
            silks[i] = Color.HSVToRGB((i*.618034f+.02f)%1,.83f,1);
            var root = runners[i] = new GameObject("Horse "+(i+1)).transform;
            Color coat = new Color(.32f,.16f,.09f);
            Part(root,new Vector3(0,1,0),new Vector3(.7f,.86f,2),coat,true);
            Part(root,new Vector3(0,1.38f,.74f),new Vector3(.45f,1,.55f),coat,true).localRotation = Quaternion.Euler(28,0,0);
            Part(root,new Vector3(0,1.7f,1.1f),new Vector3(.38f,.42f,.72f),coat,true);
            Part(root,new Vector3(0,1.53f,0),new Vector3(.6f,.8f,.65f),silks[i],true).localRotation = Quaternion.Euler(40,0,0);
            Part(root,new Vector3(0,1.94f,.34f),Vector3.one*.46f,silks[i],true);
            for(int k=0;k<4;k++)
                Part(root,new Vector3(k%2==0?.2f:-.2f,.52f,k<2?.62f:-.62f),new Vector3(.14f,1,.16f),coat);
        }
        foreach(var root in runners)
            Part(root,new Vector3(.08f,.036f,0),new Vector3(.83f,.01f,2.42f),new Color(.52f,.35f,.23f),true);
        stripe = new GameObject("Finish").transform;
        for(int k=0;k<80;k++)
            Part(stripe,new Vector3((k%2-.5f)*.24f,.05f,(k/2-19.5f)*.54f),
                new Vector3(.24f,.024f,.54f),(k+k/2)%2==0 ? navy : Color.white);
        stripe.gameObject.SetActive(false);
        for(int k=0;k<6;k++)
            Part(stripe,new Vector3(0,.2f+.4f*k,10.8f),new Vector3(.26f,.4f,.26f),k%2==0 ? navy : Color.white);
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
        while(race.Id<Race.Horses && pack.Tick<45000)
        {
            Advance();
            Present(1);
            check.Inspect(view,runners,demo,director,labels,stripe.gameObject.activeSelf);
            int tick = pack.Tick;
            int delta = demo.Plan==null ? -10000 : tick-(int)System.Math.Ceiling(demo.Plan.WinnerTick);
            string name = null;
            if(race.Id==0)
            {
                if(tick==90 || tick==330 || tick==710 || tick==900 || tick==1150 || tick==440 || tick==650 || tick==880 || tick==1090 || tick==1261) name=tick.ToString();
                if(delta==-18 || delta==0 || delta==12 || delta==70 || delta==145 || delta==230) name="finish"+delta;
            }
            else if(delta==0) name="winner"+(race.Winner+1);
            if(race.Id==1 && tick==demo.Plan?.RevealTick) name="reveal";
            bool saveClip = clip && tick%2==0 && race.Id<2;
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
        if(clip) System.IO.File.WriteAllText(System.IO.Path.ChangeExtension(capture,"count"),frame.ToString());
        Application.Quit(check.Report() ? 0 : 3);
    }

    void FixedUpdate() { if(capture==null) Advance(); }

    void Advance()
    {
        var oldPlan = demo.Plan;
        demo.Advance();
        if(oldPlan==demo.Plan) return;
        var plan = demo.Plan;
        stripe.gameObject.SetActive(false);
        if(plan==null) return;
        float gate = (float)(plan.Gate%Pack.Lap);
        stripe.SetPositionAndRotation(Track(gate),Quaternion.LookRotation(Track(gate,-1)-Track(gate)));
        Debug.Log($"Demo {race.Id} seed 173 lock {plan.LockTick} winner {plan.Winner+1} reveal {plan.RevealTick} gate {plan.Gate:F3} crossing tick {plan.WinnerTick:F3}");
    }

    void LateUpdate()
    {
        if(capture==null)
            Present(System.Math.Clamp((Time.timeAsDouble-Time.fixedTimeAsDouble)/Time.fixedDeltaTime,0,1));
        probe?.Draw();
    }

    void Present(double alpha)
    {
        double front = director.Rank(pack,alpha);
        for(int i=0;i<Race.Horses;i++)
        {
            double distance = pack.Sample(i,alpha);

            float d = (float)(distance % Pack.Lap);
            var root = runners[i];
            root.position = Track(d,Lane(i));
            root.rotation = Quaternion.LookRotation(Track(d+.1f)-Track(d-.1f));
            float phase = (float)(distance % 7) * (2*Mathf.PI/7) + i;
            for(int k=0;k<4;k++)
                root.GetChild(5+k).localRotation = Quaternion.Euler(32*Mathf.Sin(phase+k*2),0,0);
        }
        float center = (float)(front % Pack.Lap);
        Vector3 dir = (Track(center+1)-Track(center-1)).normalized;
        double time = pack.Tick-1+alpha;
        bool visible=demo.Plan!=null && time>=demo.Plan.RevealTick;
        if(stripe.gameObject.activeSelf!=visible) stripe.gameObject.SetActive(visible);
        director.Frame(runners,center,dir,time,demo.Plan,race.Id);
        UpdateOverlay(demo.Plan!=null && time>=demo.Plan.WinnerTick);
    }

    const int Header = 2*Race.Horses, Result = Header+1;
    readonly TextMesh[] labels = new TextMesh[Result+1];
    readonly Transform[] tiles = new Transform[Race.Horses];
    readonly Transform[,] pips = new Transform[Race.Horses,5];
    readonly Vector2[] slots = new Vector2[Race.Horses];
    readonly Color navy = new Color(.045f,.105f,.19f);

    void CreateOverlay()
    {
        var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        for(int i=0;i<labels.Length;i++)
        {
            var panel = new GameObject("Panel").transform;
            panel.SetParent(view.transform,false);
            bool badge = i<Race.Horses;
            float width = badge ? 44 : i<Header ? 82 : i==Header ? 1320 : 356;
            float height = badge ? 40 : i<Header ? 70 : 62;
            Color background = badge ? silks[i]*.45f : i==Result ? new Color(.04f,.38f,.27f) : navy;
            var tile = Part(panel,Vector3.forward*.1f,new Vector3(width,height,.1f),background);
            if(!badge && i<Header) tiles[i-Race.Horses]=tile;
            if(i==Result) resultPanel=tile.GetComponent<Renderer>();
            var text = labels[i] = new GameObject("Number").AddComponent<TextMesh>();
            text.transform.SetParent(panel,false);
            text.font = font;
            text.fontSize = badge ? 30 : 34;
            text.fontStyle = FontStyle.Bold;
            text.anchor = TextAnchor.MiddleCenter;
            text.characterSize = 10;
            text.GetComponent<Renderer>().sharedMaterial = font.material;
            if(i==Header) text.transform.localPosition = Vector3.left*175;
            if(i<Header) text.text = (i%Race.Horses+1).ToString();
            if(!badge && i<Header)
            {
                int horse = i-Race.Horses;
                text.transform.localPosition = Vector3.up*7;
                Part(panel,new Vector3(0,32,0),new Vector3(82,6,.05f),silks[horse]);
                for(int n=0;n<5;n++)
                {
                    var pos = new Vector3((n-2)*14,-21,0);
                    Part(panel,pos,new Vector3(11,9,.04f),new Color(.19f,.27f,.36f));
                    pips[horse,n]=Part(panel,pos-Vector3.forward*.05f,new Vector3(11,9,.04f),Color.white);
                }
            }
        }
    }

    void Place(int index, float x, float y)
    {
        float unit = 2*view.orthographicSize/720;
        var panel = labels[index].transform.parent;
        panel.localScale = Vector3.one*unit;
        panel.localPosition = new Vector3((x-640)*unit,(y-360)*unit,index==Result ? 1.8f : 2);
    }

    int previousBall = -1, previousLeader = -1;
    Renderer resultPanel;
    bool previousCrossing;
    void UpdateOverlay(bool crossed)
    {
        int used=0;
        for(int rank=0;rank<Race.Horses;rank++)
        {
            int i=director.Order[rank];
            var p = view.WorldToViewportPoint(runners[i].position+Vector3.up*1.45f);
            var slot = new Vector2(p.x*1280-42,p.y*720);
            if(director.CloseUp) slot = new Vector2(p.x*1280,Mathf.Min(585,p.y*720+40+310/view.orthographicSize));
            bool show=(!director.CloseUp || i==race.Winner) && slot.x>26 && slot.x<1254 && slot.y>104 && slot.y<634;
            for(int j=0;j<used && show;j++)
                if(Mathf.Abs(slots[j].x-slot.x)<47 && Mathf.Abs(slots[j].y-slot.y)<43) show=false;
            var panel=labels[i].transform.parent.gameObject;
            if(panel.activeSelf!=show) panel.SetActive(show);
            if(show)
            {
                slots[used++]=slot;
                Place(i,slot.x,slot.y);
            }
            Place(i+Race.Horses,52+i*84,37);
        }
        Place(Header,640,689);
        Place(Result,1070,689);
        if(race.Winner<0 && (previousLeader!=director.Leader || previousBall<0))
        {
            previousLeader=director.Leader;
            labels[Result].text = $"IN FRONT   #{previousLeader+1}";
            resultPanel.sharedMaterial.color = new Color(.12f,.22f,.34f);
        }
        if(race.Last==previousBall && crossed==previousCrossing) return;
        previousCrossing = crossed;
        previousBall = race.Last;
        for(int i=0;i<Race.Horses;i++)
            for(int n=0;n<5;n++) pips[i,n].gameObject.SetActive(n<race.Count(i));
        int number = (race.Last-1)%Race.Horses+1;
        for(int i=0;i<Race.Horses;i++)
            tiles[i].GetComponent<Renderer>().sharedMaterial.color =
                i==race.Winner ? new Color(.04f,.38f,.27f) :
                i==number-1 ? new Color(.12f,.32f,.55f) : navy;
        labels[Header].text = $"DEMO    /    BINGO RACING      {Race.Letters[(race.Last-1)/15]}{race.Last}    →    #{number}";
        if(race.Winner>=0)
        {
            resultPanel.sharedMaterial.color = new Color(.04f,.38f,.27f);
            previousLeader = -1;
        }
        if(race.Winner>=0) labels[Result].text = crossed ? $"#{race.Winner+1}   WINS!" : $"CONFIRMED   #{race.Winner+1}";
    }
}
