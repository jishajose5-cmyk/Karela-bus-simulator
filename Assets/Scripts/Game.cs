using System.Collections.Generic;
using UnityEngine;

public class Game : MonoBehaviour {
  const float END = 2400f;
  static readonly string[] Towns = {"Palakkad","Alathur","Vadakkencherry","Mannuthy","Thrissur"};
  static readonly float[] TownZ = {0,600,1100,1900,2400};
  static readonly string[] Buses = {"KSRTC Superfast","KSRTC Swift","Private Bus","Tourist Bus"};
  static readonly Color[] Paint = {new Color(.75f,.1f,.08f), new Color(1f,.5f,0), new Color(.1f,.3f,.8f), Color.white};
  Material baseMat; Dictionary<Color,Material> mats = new Dictionary<Color,Material>();
  Transform world, bus, rain; Rigidbody rb; Renderer body; Camera cam; Light sun; AudioSource horn;
  Light[] lamps = new Light[2]; GameObject[] blink = new GameObject[2];
  List<Transform> traffic = new List<Transform>();
  int gear, busId, onboard, money, blinkSide, served = -1;
  float fuel = 100, speed; bool night, high = true; string msg = "Select gear 1, then hold GO";

  [RuntimeInitializeOnLoadMethod]
  static void Boot() { new GameObject("Game").AddComponent<Game>(); }

  static float RoadX(float z) { return Mathf.Sin(z * .006f) * 60f; }

  GameObject Box(Vector3 p, Vector3 s, Color c, Transform parent, bool solid = false, PrimitiveType t = PrimitiveType.Cube) {
    var g = GameObject.CreatePrimitive(t);
    g.transform.SetParent(parent, false); g.transform.localPosition = p; g.transform.localScale = s;
    Material m;
    if (!mats.TryGetValue(c, out m)) { m = new Material(baseMat); m.color = c; mats[c] = m; }
    g.GetComponent<Renderer>().sharedMaterial = m;
    if (!solid) Destroy(g.GetComponent<Collider>());
    return g;
  }

  void Start() {
    Application.targetFrameRate = 30;
    Screen.sleepTimeout = SleepTimeout.NeverSleep;
    baseMat = Resources.Load<Material>("Base");
    world = new GameObject("World").transform;
    BuildMap(); BuildBus();
    cam = new GameObject("Cam").AddComponent<Camera>();
    cam.gameObject.AddComponent<AudioListener>();
    cam.clearFlags = CameraClearFlags.SolidColor; cam.farClipPlane = 450;
    sun = new GameObject("Sun").AddComponent<Light>();
    sun.type = LightType.Directional; sun.shadows = LightShadows.Hard;
    sun.transform.rotation = Quaternion.Euler(50, -30, 0);
    SetNight(false);
    rain = new GameObject("Rain").transform;
    for (int i = 0; i < 120; i++)
      Box(new Vector3(Random.Range(-20f,20f), Random.Range(0f,15f), Random.Range(-10f,40f)), new Vector3(.03f,.6f,.03f), Color.cyan, rain);
    rain.gameObject.SetActive(false);
    var clip = AudioClip.Create("horn", 22050, 1, 22050, false);
    var d = new float[22050];
    for (int i = 0; i < d.Length; i++) d[i] = .3f * (Mathf.Sin(i*2*Mathf.PI*370/22050f) + Mathf.Sin(i*2*Mathf.PI*466/22050f));
    clip.SetData(d, 0);
    horn = gameObject.AddComponent<AudioSource>(); horn.clip = clip;
  }

  void BuildMap() {
    Random.InitState(544);
    Box(new Vector3(0,-1,1200), new Vector3(600,2,2800), new Color(.2f,.5f,.15f), world, true);
    for (float z = -50; z < END + 60; z += 10) {
      float x = RoadX(z);
      var rot = Quaternion.LookRotation(new Vector3(RoadX(z+5)-RoadX(z-5), 0, 10));
      Box(new Vector3(x,.02f,z), new Vector3(14,.04f,11), new Color(.15f,.15f,.16f), world).transform.rotation = rot;
      Box(new Vector3(x,.06f,z), new Vector3(.25f,.02f,4), Color.yellow, world).transform.rotation = rot;
      int town = -1;
      for (int i = 0; i < 5; i++) if (Mathf.Abs(z - TownZ[i]) < (i == 0 || i == 4 ? 120 : 60)) town = i;
      for (int side = -1; side <= 1; side += 2) {
        if (town >= 0) {
          if (((int)z / 10) % 2 == 0) House(new Vector3(x + side*Random.Range(16f,30f), 0, z));
        } else if (z > 750 && z < 950) {
          Box(new Vector3(x+side*25, .03f, z), new Vector3(30,.05f,9), new Color(.55f,.75f,.2f), world);
        } else Palm(new Vector3(x + side*Random.Range(11f,45f), 0, z));
      }
      if (((int)z / 10) % 12 == 0) {
        float h = z > 1400 && z < 1800 ? 90 : 55;
        for (int side = -1; side <= 1; side += 2)
          Box(new Vector3(x + side*(z > 1400 && z < 1800 ? 90 : 150), 0, z), new Vector3(120,h,140), new Color(.1f,.35f,.12f), world, false, PrimitiveType.Sphere);
      }
    }
    // River and bridge rails
    Box(new Vector3(0,.04f,850), new Vector3(600,.01f,40), new Color(.1f,.4f,.7f), world);
    Box(new Vector3(RoadX(850),.08f,850), new Vector3(14,.05f,44), Color.gray, world);
    for (int side = -1; side <= 1; side += 2)
      Box(new Vector3(RoadX(850)+side*7.3f,.7f,850), new Vector3(.4f,1.4f,44), Color.white, world, true);
    // Bus stops (yellow) and petrol pumps (red roof)
    foreach (float z in TownZ) {
      float x = RoadX(z);
      Box(new Vector3(x-10,3,z), new Vector3(3,.3f,8), Color.yellow, world);
      Box(new Vector3(x-11,1.5f,z), new Vector3(.3f,3,7), Color.gray, world, true);
      Box(new Vector3(x+12,4,z+30), new Vector3(6,.5f,10), Color.red, world);
      Box(new Vector3(x+12,1,z+30), new Vector3(1,2,1), Color.white, world, true);
    }
    for (int i = 0; i < 8; i++) {
      var car = new GameObject("Car").transform;
      Box(new Vector3(0,1,0), new Vector3(2,1.4f,4), Paint[i%4], car, true);
      car.position = new Vector3(0,0,150 + i*290);
      traffic.Add(car);
    }
    StaticBatchingUtility.Combine(world.gameObject);
  }

  void House(Vector3 p) {
    Color[] c = {Color.white, new Color(.9f,.75f,.5f), new Color(.5f,.75f,.85f), new Color(.85f,.55f,.55f)};
    float h = Random.Range(4f,10f);
    Box(p + Vector3.up*h/2, new Vector3(8,h,9), c[Random.Range(0,4)], world, true);
    Box(p + Vector3.up*(h+.4f), new Vector3(9,.8f,10), new Color(.55f,.2f,.1f), world);
  }

  void Palm(Vector3 p) {
    Box(p + Vector3.up*3.5f, new Vector3(.5f,3.5f,.5f), new Color(.4f,.28f,.15f), world, false, PrimitiveType.Cylinder);
    for (int a = 0; a < 180; a += 60)
      Box(p + Vector3.up*7, new Vector3(6,.15f,1), new Color(.1f,.55f,.1f), world).transform.rotation = Quaternion.Euler(0,a,0);
  }

  void BuildBus() {
    bus = new GameObject("Bus").transform;
    bus.position = new Vector3(-3.5f, 1.8f, -30);
    bus.gameObject.AddComponent<BoxCollider>().size = new Vector3(2.6f,3,10);
    rb = bus.gameObject.AddComponent<Rigidbody>();
    rb.mass = 9000; rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
    body = Box(Vector3.zero, new Vector3(2.6f,2.6f,10), Paint[0], bus).GetComponent<Renderer>();
    Box(new Vector3(0,.45f,0), new Vector3(2.65f,.9f,9.2f), new Color(.1f,.15f,.2f), bus);
    for (int i = 0; i < 2; i++) {
      int s = i*2-1;
      foreach (int z in new[]{-3,3})
        Box(new Vector3(s*1.3f,-1.2f,z), new Vector3(1.1f,.25f,1.1f), Color.black, bus, false, PrimitiveType.Cylinder).transform.localRotation = Quaternion.Euler(0,0,90);
      blink[i] = Box(new Vector3(s*1.1f,-.5f,5.05f), new Vector3(.3f,.3f,.1f), new Color(1,.6f,0), bus);
      var l = new GameObject("Lamp").AddComponent<Light>();
      l.transform.SetParent(bus, false); l.transform.localPosition = new Vector3(s,-.5f,5.2f);
      l.type = LightType.Spot; l.range = 60; l.spotAngle = 55; l.intensity = 3; l.enabled = false;
      lamps[i] = l;
    }
  }

  void SetNight(bool n) {
    night = n;
    sun.intensity = n ? .1f : 1.1f;
    cam.backgroundColor = n ? new Color(.02f,.03f,.08f) : new Color(.55f,.75f,.95f);
    RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
    RenderSettings.ambientLight = n ? new Color(.1f,.1f,.18f) : new Color(.5f,.5f,.55f);
  }

  // Touch layout in a 16 x 9 style grid
  static Rect R(float col, float row, float w = 2) {
    float u = Screen.width / 16f, v = Screen.height / 9f;
    return new Rect(col*u, row*v, w*u - 6, v - 6);
  }
  static bool Held(Rect r) {
    foreach (var t in Input.touches)
      if (r.Contains(new Vector2(t.position.x, Screen.height - t.position.y))) return true;
    return false;
  }
  static bool Tap(Rect r) {
    foreach (var t in Input.touches)
      if (t.phase == TouchPhase.Began && r.Contains(new Vector2(t.position.x, Screen.height - t.position.y))) return true;
    return false;
  }

  void Update() {
    if (Tap(R(14,3))) gear = Mathf.Min(gear+1, 5);
    if (Tap(R(14,4))) { if (gear > -1) { if (gear != 0 || Mathf.Abs(speed) < 1) gear--; } }
    if (Tap(R(0,2))) { busId = (busId+1)%4; body.material.color = Paint[busId]; }
    if (Tap(R(2,2))) SetNight(!night);
    if (Tap(R(4,2))) rain.gameObject.SetActive(!rain.gameObject.activeSelf);
    if (Tap(R(6,2))) { lamps[0].enabled = lamps[1].enabled = !lamps[0].enabled; }
    if (Tap(R(8,2))) blinkSide = blinkSide == -1 ? 0 : -1;
    if (Tap(R(10,2))) blinkSide = blinkSide == 1 ? 0 : 1;
    if (Tap(R(12,2))) horn.Play();
    if (Tap(R(14,2))) { high = !high; cam.farClipPlane = high ? 450 : 220; sun.shadows = high ? LightShadows.Hard : LightShadows.None; }
    bool on = Time.time % 1 < .5f;
    blink[0].SetActive(blinkSide != -1 || on); blink[1].SetActive(blinkSide != 1 || on);
    if (Tap(R(14,5))) Service();
    foreach (var c in traffic) {
      float z = c.position.z, gap = Vector3.Distance(c.position, bus.position);
      if (gap > 12) z += 12 * Time.deltaTime;
      if (z > END) z = 0;
      c.position = new Vector3(RoadX(z)-3.5f, 0, z);
    }
    if (rain.gameObject.activeSelf) {
      rain.position = new Vector3(bus.position.x, 0, bus.position.z);
      foreach (Transform d in rain) {
        d.localPosition += Vector3.down * 25 * Time.deltaTime;
        if (d.localPosition.y < 0) d.localPosition += Vector3.up * 15;
      }
    }
  }

  void Service() {
    if (Mathf.Abs(speed) > 1) { msg = "Stop the bus first"; return; }
    for (int i = 0; i < 5; i++) {
      float x = RoadX(TownZ[i]);
      if (Vector3.Distance(bus.position, new Vector3(x+6, 1.8f, TownZ[i]+30)) < 14) { fuel = 100; msg = "Tank full"; return; }
      if (Vector3.Distance(bus.position, new Vector3(x-5, 1.8f, TownZ[i])) < 14) {
        if (served == i) { msg = "Drive to the next town"; return; }
        int off = Random.Range(0, onboard+1), inn = Random.Range(3, 15);
        money += off*40; onboard = Mathf.Min(50, onboard - off + inn); served = i;
        msg = Towns[i] + ": " + off + " got down, " + inn + " waiting boarded"; return;
      }
    }
    msg = "Stop beside a yellow bus stop or red-roof pump";
  }

  void FixedUpdate() {
    float steer = (Held(R(2,7)) ? 1 : 0) - (Held(R(0,7)) ? 1 : 0);
    bool go = Held(R(14,7)) && fuel > 0, brake = Held(R(12,7));
    float max = gear < 0 ? 5 : gear * 6.5f;
    speed = Vector3.Dot(rb.velocity, bus.forward);
    float target = speed;
    if (brake) target = Mathf.MoveTowards(speed, 0, 9*Time.fixedDeltaTime);
    else if (go && gear != 0) target = Mathf.MoveTowards(speed, gear < 0 ? -max : max, (gear < 0 ? 2.5f : 4.5f - gear*.5f)*Time.fixedDeltaTime);
    else target = Mathf.MoveTowards(speed, 0, 1.2f*Time.fixedDeltaTime);
    var v = bus.forward * target; v.y = rb.velocity.y; rb.velocity = v;
    rb.angularVelocity = Vector3.up * steer * Mathf.Clamp(target/10f, -1, 1) * .7f;
    fuel = Mathf.Max(0, fuel - Mathf.Abs(target)*Time.fixedDeltaTime*.015f);
  }

  void LateUpdate() {
    cam.transform.position = Vector3.Lerp(cam.transform.position, bus.position - bus.forward*17 + Vector3.up*7, 5*Time.deltaTime);
    cam.transform.LookAt(bus.position + bus.forward*6);
  }

  void OnGUI() {
    GUI.skin.button.fontSize = GUI.skin.box.fontSize = Screen.height / 32;
    int near = 0;
    for (int i = 1; i < 5; i++) if (Mathf.Abs(bus.position.z-TownZ[i]) < Mathf.Abs(bus.position.z-TownZ[near])) near = i;
    GUI.Box(R(0,0,16), Buses[busId] + " | Near " + Towns[near] + " | " + (int)(Mathf.Abs(speed)*3.6f) + " km/h | Gear " + (gear < 0 ? "R" : gear == 0 ? "N" : gear.ToString()) + " | Fuel " + (int)fuel + "% | Pax " + onboard + " | Rs " + money);
    GUI.Box(R(3,1,10), msg);
    string[] top = {"BUS","NIGHT","RAIN","LIGHT","< IND","IND >","HORN","GFX"};
    for (int i = 0; i < 8; i++) GUI.Box(R(i*2,2), top[i]);
    GUI.Box(R(14,3), "GEAR +"); GUI.Box(R(14,4), "GEAR -"); GUI.Box(R(14,5), "STOP/FUEL");
    GUI.Box(R(0,7), "LEFT"); GUI.Box(R(2,7), "RIGHT"); GUI.Box(R(12,7), "BRAKE"); GUI.Box(R(14,7), "GO");
  }
}


