using UnityEngine;

namespace PetProto.ToyFactory
{
    public sealed partial class GiftShelfStudy
    {
        // The 1600 × 900 title illustration has its own camera position, outside all playable lanes.
        const float TitleY=500, LabelTop=399, LabelGap=58;
        Transform titleRoot, titleCloud, titleCity, titleBear, titleBridge, titleDeck, titleNear;
        Transform titleHands, titleWheel, titlePillow, titleMofu, titleTail, titleCursor;
        readonly Transform[] pennants=new Transform[6], motes=new Transform[26];
        readonly SpriteRenderer[] titleRows=new SpriteRenderer[5];
        readonly Sprite[] titleText=new Sprite[10];
        enum Page { Main, Confirm, Sound, Credits }
        Page page;
        int selection;
        float menuAge, driftX;
        Vector3 lastPointer;
        public bool AtTitle => titleRoot && titleRoot.gameObject.activeSelf;

        void BuildTitle()
        {
            titleRoot=new GameObject("被遺忘之國").transform;
            titleRoot.SetParent(transform,false);
            titleRoot.position=new Vector3(0,TitleY,0);
            Texture2D Art(string key)=>Resources.Load<Texture2D>("Cozy/KingdomMenu/"+key);
            SpriteRenderer Add(Sprite sprite,int order,float x,float y,float w,float h,Transform parent=null)
            {
                var item=Piece(sprite,1,order,0,0,w/100,h/100,Color.white);
                item.transform.SetParent(parent?parent:titleRoot,false);
                item.transform.localPosition=new Vector3((x-800)/100,(450-y)/100,0);
                return item;
            }
            Transform Layer(string key,int order,float x=800,float y=450,float w=1600,float h=900,Transform parent=null)
                => Add(Cut(Art(key),0,0,1,1),order,x,y,w,h,parent).transform;

            Layer("Night",1);
            titleCloud=Layer("Cloud",2);
            titleCity=Layer("City",3);
            titleBear=Layer("Bear",4);
            titleHands=Layer("Hands",5,923,373,100,100,titleBear);
            var rag=Cut(Art("Rag"),0,0,1,1);
            for(int i=0;i<pennants.Length;i++)
            {
                float u=(i+1)/8f, size=.34f+.23f*Mathf.Pow(Mathf.Sin(i),2);
                var pivot=new GameObject("Pennant").transform;
                pivot.SetParent(titleBear,false);
                pivot.localPosition=new Vector3(146+648*u-41*u*u,177-494*u+492*u*u,0)/100;
                pennants[i]=pivot;
                Add(rag,6,800,450+42*size,40*size,90*size,pivot);
            }
            titleBridge=Layer("Bridge",7);
            titleWheel=Layer("Wheel",8,685,837,340,340,titleBridge);
            Layer("Shade",9);
            titleDeck=Layer("Deck",10);
            var rest=Resources.Load<Texture2D>("Cozy/PillowRest");
            var pillow=Add(Cut(rest,34f/rest.width,42f/rest.height,296f/rest.width,300f/rest.height),11,1210,647,190,190,titleDeck);
            pillow.flipX=true;
            titlePillow=pillow.transform;
            titleMofu=Add(hoverBody,13,1330,480,170,170,titleDeck).transform;
            var tail=Resources.Load<Texture2D>("Cozy/MofuTail");
            titleTail=Add(Cut(tail,0,0,1,1),12,1343,495,tail.width*.29f,tail.height*.29f,titleDeck).transform;
            titleNear=Layer("Near",14);
            // Overscan the clipped edges while the mouse moves the foreground.
            titleNear.localScale*=1.06f;
            titleDeck.localScale*=1.035f;
            titleBridge.localScale*=1.03f;
            titleCity.localScale*=1.015f;
            titleCloud.localScale*=1.065f;
            // Keep moving sprites inside the illustrated frame on non-16:9 displays.
            foreach(float sign in new[]{-1f,1f})
            {
                Add(glint,20,800,450+sign*950,3600,1000, titleRoot).color=Eye.backgroundColor;
                Add(glint,20,800+sign*1300,450,1000,900, titleRoot).color=Eye.backgroundColor;
            }
            var dust=Cut(Art("Dust"),0,0,1,1);
            for(int i=0;i<motes.Length;i++) motes[i]=Add(dust,15,0,0,14+i%4*4,14+i%4*4).transform;
            Layer("Logo",16,336,217,480,111);
            Layer("English",16,336,301,430,44);
            var labels=Art("Labels");
            for(int i=0;i<titleText.Length;i++) titleText[i]=Cut(labels,0,i*.1f,1,.1f);
            for(int i=0;i<titleRows.Length;i++) titleRows[i]=Add(titleText[i],17,336,LabelTop+i*LabelGap,470,64);
            titleCursor=Add(dust,18,245,LabelTop,46,46).transform;
            lastPointer=Input.mousePosition;
            selection=Vitals.Progress.Empty?1:0;
        }

        int FirstChoice => page==Page.Main && Vitals.Progress.Empty?1:0;
        int Choices => page==Page.Main?5:2;

        void TitleInput(float dt)
        {
            menuAge+=dt;
            var point=Input.mousePosition;
            bool click=Input.GetMouseButtonDown(0);
            if(point!=lastPointer || click)
            {
                lastPointer=point;
                var local=Eye.ScreenToWorldPoint(point);
                float row=((TitleY-local.y)*100+450-LabelTop)/LabelGap;
                int index=Mathf.RoundToInt(row);
                if(index>=FirstChoice && index<Choices && Mathf.Abs(row-index)<.47f && Mathf.Abs(local.x+4.64f)<1.95f)
                    selection=index;
                else click=false;
            }
            if(Input.GetKeyDown(KeyCode.Escape)) { page=Page.Main; selection=FirstChoice; return; }
            int move=Input.GetKeyDown(KeyCode.UpArrow)||Input.GetKeyDown(KeyCode.W)?-1:
                Input.GetKeyDown(KeyCode.DownArrow)||Input.GetKeyDown(KeyCode.S)?1:0;
            if(move!=0) selection=FirstChoice+(selection-FirstChoice+move+Choices)%(Choices-FirstChoice);
            if(click || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Space))
                ChooseTitle(selection);
        }

        public void ChooseTitle(int index)
        {
            if(!AtTitle || index<FirstChoice || index>=Choices) return;
            if(page!=Page.Main && index==1) { page=Page.Main; selection=FirstChoice; return; }
            if(page==Page.Sound) { AudioListener.volume=AudioListener.volume>0?0:1; return; }
            if(page==Page.Credits) { page=Page.Main; selection=3; return; }
            if(page==Page.Confirm || index<=1)
            {
                if(page==Page.Main && index==1 && !Vitals.Progress.Empty) { page=Page.Confirm; selection=1; return; }
                bool resume=page==Page.Main && index==0;
                titleRoot.gameObject.SetActive(false);
                Vitals.enabled=true;
                if(resume) RestoreProgress(Vitals.Progress.Keys(),Vitals.Progress.AtLamp);
                else
                {
                    Vitals.Progress.StartOver();
                    EnterOpening();
                }
                return;
            }
            if(index==4)
            {
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying=false;
#else
                Application.Quit();
#endif
                return;
            }
            page=index==2?Page.Sound:Page.Credits;
            selection=page==Page.Sound?0:1;
        }

        void DrawTitle()
        {
            Eye.orthographic=true;
            Eye.orthographicSize=Mathf.Max(4.5f,8/Eye.aspect);
            Eye.transform.SetPositionAndRotation(new Vector3(0,TitleY,-7),Quaternion.identity);
            float t=menuAge;
            driftX=Mathf.Lerp(driftX,Mathf.Clamp01(lastPointer.x/Mathf.Max(1,Screen.width))-.5f,.08f);
            float q=driftX*.18f+Mathf.Sin(t*.24f)*.036f;
            titleCloud.localPosition=Vector3.right*(.47f*Mathf.Sin(t*.13f));
            titleCity.localPosition=Vector3.right*q*.35f;
            titleBear.localPosition=Vector3.right*q;
            titleBridge.localPosition=Vector3.right*q*1.34f;
            titleDeck.localPosition=Vector3.right*q*1.86f;
            titleNear.localPosition=Vector3.right*q*2.64f;
            titleHands.localRotation=Quaternion.Euler(0,0,-50-t*.74f);
            titleWheel.localRotation=Quaternion.Euler(0,0,t*2.4f);
            for(int i=0;i<pennants.Length;i++) pennants[i].localRotation=Quaternion.Euler(0,0,7*Mathf.Sin(t*1.6f+i));
            titlePillow.localPosition=new Vector3(4.1f,-1.97f+.016f*Mathf.Sin(t*2),0);
            float y=-.3f+.12f*Mathf.Sin(t*2);
            titleMofu.localPosition=new Vector3(5.3f,y,0);
            titleTail.localPosition=new Vector3(5.43f,y-.15f,0);
            titleTail.localRotation=Quaternion.Euler(0,0,9*Mathf.Sin(t*3));
            for(int i=0;i<motes.Length;i++)
                motes[i].localPosition=new Vector3(-2.26f+i*139%1000*.01f+.26f*Mathf.Sin(t*.5f+i),
                    -4.82f+(i*127+t*(8+i%8))%975*.01f,0);
            for(int i=0;i<titleRows.Length;i++)
            {
                var row=titleRows[i];
                row.enabled=i<Choices;
                if(!row.enabled) continue;
                int label=page==Page.Main?i:i==1?6:page==Page.Sound?(AudioListener.volume==0?8:7):page==Page.Credits?9:5;
                row.sprite=titleText[label];
                row.color=i<FirstChoice?new Color(.45f,.43f,.55f):i==selection?new Color(1,.94f,.79f):new Color(.75f,.72f,.85f);
            }
            titleCursor.localPosition=new Vector3(page==Page.Confirm&&selection==0?-6.35f:-5.55f,
                (450-LabelTop-selection*LabelGap)/100,0);
        }
    }
}