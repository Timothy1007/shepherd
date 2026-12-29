using UnityEngine;

namespace PetProto.ToyFactory
{
    // Depth by repetition: each area picks a few props and echoes each prop far, middle and near.
    // Far copies are small, pale and soft. Near copies are large, dark and soft, and may cross the hero briefly.
    public sealed partial class GiftShelfStudy
    {
        const float CloseRate=1.25f;
        Material closeInk;

        Texture2D silhouettes;
        Sprite Silhouette(int x,int y,int w,int h)
        {
            if(!silhouettes) silhouettes=Resources.Load<Texture2D>("Cozy/BenchSilhouettes");
            const float pixels=2048;
            return Cut(silhouettes,x/pixels,y/pixels,w/pixels,h/pixels);
        }

        void BuildDepth()
        {
            closeInk=new Material(nearInk);
            closeInk.SetFloat("_Depth",2);
            var mill=Resources.Load<Texture2D>("Cozy/DormantMill");
            var drum=Cut(mill,0,700/1600f,440/1600f,440/1600f);
            var spool=MillCut(1515,768,532,648);
            var rolls=StudioCut(0,646,1024,846);
            var closeSpool=Silhouette(0,0,768,768);
            var closeNeedle=Silhouette(768,0,768,768);
            var closeWheel=Silhouette(0,768,768,768);
            var closeRolls=Silhouette(768,768,768,768);
            var curtain=StudioCut(1060,0,420,600);
            var post=DetailCut(1040,0,96,2000);
            var loop=ThreadCut(0,0,ThreadCell,ThreadCell*2);
            var tangle=ThreadCut(ThreadCell,0,ThreadCell,ThreadCell*2);
            var needle=ThreadCut(ThreadCell*4,0,ThreadCell,ThreadCell*2);
            var hatpin=ThreadCut(ThreadCell*5,0,ThreadCell,ThreadCell*2);
            var far=new Color(.72f,.7f,.92f);
            var middle=new Color(.6f,.56f,.76f);

            // X and Y are what is seen when the camera is centred on the prop at that height.
            Transform Echo(Sprite art,float rate,int order,float x,float y,float cameraY,float width,float height,float angle=0,float light=1)
            {
                bool close=rate>=CloseRate;
                if(close)
                {
                    if(art==spool) art=closeSpool;
                    else if(art==needle) art=closeNeedle;
                    else if(art==drum) art=closeWheel;
                    else if(art==rolls) art=closeRolls;
                }
                var piece=Piece(art,rate,order,x*rate,y-Rise(rate,cameraY),width,height,
                    rate>1?new Color(.36f*light,.3f*light,.52f*light):rate<.8f?far:middle,angle);
                if(close) piece.sharedMaterial=closeInk;
                if(art==post) liftSilhouette=piece;
                if(art==glint) piece.color=new Color(.24f,.19f,.35f);
                return piece.transform;
            }
            const float high=2, low=-6;

            // Packing corner: cloth rolls and curtains. The far rolls are already in DressMillWalls.
            Echo(rolls,1.3f,14,-22.6f,-2.5f,high,6.6f,5.5f);
            // These plates already carry their own dark ink. Keep the cut edges legible in motion.
            void NearPanel(Sprite art,float x,float y,float cameraY,float width,float angle)
            {
                const float rate=1.28f;
                var panel=Piece(art,rate,13,x*rate,y-Rise(rate,cameraY),width,width*.5f,Color.white,angle);
                panel.sharedMaterial=closeInk;
            }
            var shears=SalvagePanel(0,2);
            var belts=SalvagePanel(1,2);
            NearPanel(shears,-12.75f,-1.12f,high,6.9f,-5);
            NearPanel(belts,-1.32f,6.19f,high,7.15f,-8);
            NearPanel(belts,5.89f,-11.38f,low,8.2f,171);
            Echo(curtain,1.36f,15,-23.6f,4.3f,high,3.3f,4.7f);
            Echo(curtain,1.28f,14,-12.9f,5.2f,high,2.9f,4.3f,4);
            Echo(curtain,.72f,-61,-13.2f,3.7f,high,1.9f,2.8f);

            // Broken table: spools, needles and loose thread, from the wall behind to the lens.
            Echo(spool,.68f,-60,-10.9f,.5f,high,1.05f,1.35f,-5);
            Echo(spool,.68f,-60,-9.7f,.32f,high,.9f,1.15f,9);
            Echo(spool,.86f,-40,-5.9f,.64f,high,1.3f,1.65f,6);
            const float spoolRate=1.36f;
            var shelf=Piece(SalvagePanel(0,3),spoolRate,12,-8.34f*spoolRate,-7.27f-Rise(spoolRate,high),
                8.75f,4.38f,Color.white);
            shelf.sharedMaterial=closeInk;
            Echo(spool,spoolRate,15,-6.3f,-3.5f,high,3.5f,4.4f,7);
            Echo(needle,.72f,-59,-8.2f,1,high,1.05f,2.1f,-9);
            Echo(needle,.86f,-39,-11.4f,1.05f,high,1.3f,2.6f,7);
            Echo(needle,1.28f,15,-10.9f,-1.13f,high,2.43f,4.86f,26);
            Echo(hatpin,1.3f,14,-6.5f,-1.5f,high,1.7f,3.4f,-11);
            Echo(loop,1.3f,14,-8.9f,-1.45f,high,1.45f,2.9f,-7);
            Echo(tangle,1.3f,14,-8.1f,-1.7f,high,1.3f,2.6f,9);

            // Drive shaft: the same wheel hangs behind, turns in the mill and passes close to the lens.
            Echo(glint,.66f,-71,-.4f,1.4f,low,.05f,11.8f);
            farPulley=Echo(drum,.66f,-70,-.4f,-4.5f,low,1.9f,1.9f);
            Echo(glint,.82f,-59,7.1f,1.7f,low,.06f,11.8f);
            eastPulley=Echo(drum,.82f,-58,7.1f,-4.2f,low,2.3f,2.3f);
            Echo(drum,1.32f,14,1.6f,6.8f,high,5.6f,5.6f);
            Echo(drum,1.32f,14,2.19f,-11.42f,low,4.34f,4.34f);
            Echo(LoftCut(1440,1100,608,620),1.3f,14,7.87f,-10.28f,low,2.94f,3.02f,-13,1.4f);
            Echo(rolls,1.3f,14,-6.6f,-9.5f,low,6.8f,5.6f);
            Echo(rolls,.68f,-62,-.9f,-7.6f,low,3,2.5f,0);
            Echo(loop,1.3f,14,-.7f,-9.6f,low,1.5f,3,8);
            Echo(tangle,1.3f,14,.2f,-9.9f,low,1.4f,2.8f,-6);

            // Lift: one post of the far shaft stands in front and crosses the whole view for a moment.
            Echo(post,1.4f,16,11,-1.6f,high,.76f,19.5f,0,2.3f);
            Echo(spool,.84f,-41,11.6f,-6.9f,low,1.2f,1.5f,7);
            Echo(loop,1.3f,14,13.2f,-1.5f,high,1.4f,2.8f,6);
            // Below the plank line: the clockwork mouse is fought right here.
            Echo(spool,1.3f,14,14.9f,-2.75f,high,3.1f,3.94f,-24);
            Echo(hatpin,1.3f,14,15.36f,-2.65f,high,1.86f,3.72f,17);
            Echo(rolls,.74f,-61,14.3f,.55f,high,2.7f,2.25f);
        }
    }
}
