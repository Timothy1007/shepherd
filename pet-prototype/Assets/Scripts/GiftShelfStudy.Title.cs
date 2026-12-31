using UnityEngine;

namespace PetProto.ToyFactory
{
    public sealed partial class GiftShelfStudy
    {
        // The 1600 × 900 title illustration has its own camera position, outside all playable lanes.
        const float TitleY=500, LabelTop=399, LabelGap=58;
        Transform titleRoot, titleCursor;
        readonly Transform[] motes=new Transform[26];
        // The name of the game in both languages. It fades out with the menu when play begins.
        readonly SpriteRenderer[] titleNames=new SpriteRenderer[2];
        readonly SpriteRenderer[] titleRows=new SpriteRenderer[5];
        readonly Sprite[] titleText=new Sprite[10];
        enum Page { Main, Confirm, Sound, Credits }
        Page page;
        int selection;
        float menuAge, driftX;
        Vector3 lastPointer;
        public bool AtTitle => titleRoot && titleRoot.gameObject.activeSelf;

        SpriteRenderer TitlePiece(Sprite sprite,int order,float x,float y,float w,float h,Transform parent=null)
        {
            var item=Piece(sprite,1,order,0,0,w/100,h/100,Color.white);
            item.transform.SetParent(parent?parent:titleRoot,false);
            item.transform.localPosition=new Vector3((x-800)/100,(450-y)/100,0);
            return item;
        }

        void BuildTitle()
        {
            titleRoot=new GameObject("被遺忘之國").transform;
            titleRoot.SetParent(transform,false);
            titleRoot.position=new Vector3(0,TitleY,0);
            Texture2D Art(string key)=>Resources.Load<Texture2D>("Cozy/KingdomMenu/"+key);
            BuildWeb();
            // Keep moving sprites inside the illustrated frame on non-16:9 displays.
            foreach(float sign in new[]{-1f,1f})
            {
                TitlePiece(glint,93,800,450+sign*950,3600,1000, titleRoot).color=Eye.backgroundColor;
                TitlePiece(glint,93,800+sign*1300,450,1000,900, titleRoot).color=Eye.backgroundColor;
            }
            var dust=Cut(Art("Dust"),0,0,1,1);
            for(int i=0;i<motes.Length;i++) motes[i]=TitlePiece(dust,88,0,0,14+i%4*4,14+i%4*4).transform;
            titleNames[0]=TitlePiece(Cut(Art("Logo"),0,0,1,1),90,336,217,480,111);
            titleNames[1]=TitlePiece(Cut(Art("English"),0,0,1,1),90,336,301,430,44);
            var labels=Art("Labels");
            for(int i=0;i<titleText.Length;i++) titleText[i]=Cut(labels,0,i*.1f,1,.1f);
            for(int i=0;i<titleRows.Length;i++) titleRows[i]=TitlePiece(titleText[i],91,336,LabelTop+i*LabelGap,470,64);
            titleCursor=TitlePiece(dust,92,245,LabelTop,46,46).transform;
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
            bool confirm=Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Space);
            if(LeavingTitle) { StepLeaving(dt,click || confirm); return; }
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
            if(click || confirm) PickTitle(selection);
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
            DrawWeb(t,q);
            float shown=LeavingTitle?1-Mathf.Clamp01(leaving/WordsGone):1;
            foreach(var item in titleNames) item.color=new Color(1,1,1,shown);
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
                var ink=i<FirstChoice?new Color(.45f,.43f,.55f):i==selection?new Color(1,.94f,.79f):new Color(.75f,.72f,.85f);
                ink.a=shown;
                row.color=ink;
            }
            titleCursor.gameObject.SetActive(shown>.5f);
            titleCursor.localPosition=new Vector3(page==Page.Confirm&&selection==0?-6.35f:-5.55f,
                (450-LabelTop-selection*LabelGap)/100,0);
        }
    }
}