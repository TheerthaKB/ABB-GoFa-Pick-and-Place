using System; using System.Collections.Generic; using System.IO; using GoFaCell.Core;
class Cyc {
  static StreamWriter w; static double[] q; static double T=0; static string mode="free";
  static double[] Home(){ double[] h=new double[6]; for(int i=0;i<6;i++) h[i]=CellLayout.HomeDeg[i]*GoFaModel.Rad; return h; }
  static void Dump(JointTrajectory t,string label,bool held,ref double maxJ){
    double prev=0; double[] last=null;
    for(double s=0;s<=t.Duration+1e-9;s+=0.05){ var qq=t.Sample(s); w.WriteLine(label+","+(held?1:0)+","+string.Join(",",Array.ConvertAll(qq,v=>(v/GoFaModel.Rad).ToString("F4")))); 
       if(last!=null){ for(int j=0;j<6;j++){ double sp=Math.Abs(qq[j]-last[j])/0.05/GoFaModel.Rad; double lim=GoFaModel.MaxSpeedDeg[j]; if(sp>lim*1.001) Console.WriteLine("SPEED VIOLATION "+label+" j"+(j+1)+" "+sp.ToString("F1")+">"+lim); maxJ=Math.Max(maxJ,sp/lim);} }
       last=qq; }
    w.WriteLine(label+","+(held?1:0)+","+string.Join(",",Array.ConvertAll(t.End,v=>(v/GoFaModel.Rad).ToString("F4"))));
    T+=t.Duration; q=t.End;
  }
  static bool J(Vec3 w_, string label, bool held, ref double mx, double sp=0.6){ JointTrajectory t; double[] qe; string err; Vec3 jaw=new Vec3(1,0,0);
    if(!MotionPlanner.ToolDownMove(q,CellLayout.ToRobot(w_),jaw,sp,out t,out qe,out err)){Console.WriteLine("FAIL "+label+" "+err);return false;} Dump(t,label,held,ref mx); return true; }
  static bool L(Vec3 w_, string label, bool held, ref double mx, double sp=0.6){ JointTrajectory t; double[] qe; string err;
    if(!MotionPlanner.LinearMove(q,CellLayout.ToRobot(w_),sp,out t,out qe,out err)){Console.WriteLine("FAIL "+label+" "+err);return false;} Dump(t,label,held,ref mx); return true; }
  static bool H(ref double mx){ var t=MotionPlanner.JointMove(q,Home(),0.6); Dump(t,"toHome",false,ref mx); return true; }
  static void Main(){
    w=new StreamWriter("cycle.csv"); q=Home(); double mx=0; int fails=0; double cycleT=0;
    Vec3 up=new Vec3(0,CellLayout.ApproachHeight,0);
    Console.WriteLine("Home TCP (robot-local): "+GoFaModel.Tcp(q,CellLayout.TcpOffset).P);
    for(int cell=0;cell<9;cell++){
      double t0=T; Vec3 pick=CellLayout.PickCenter, place=CellLayout.PlaceCenter(cell);
      bool ok=J(pick+up,"toPickAbove",false,ref mx)&&L(pick,"descendPick",false,ref mx)&&L(pick+up,"liftPick",true,ref mx)
        &&J(place+up,"toPlaceAbove",true,ref mx)&&L(place,"descendPlace",true,ref mx)&&L(place+up,"liftPlace",false,ref mx)
        &&H(ref mx);
      if(!ok) fails++; cycleT=T-t0;
    }
    w.Close(); Console.WriteLine("fails="+fails+" lastCycleMotionTime(s)="+cycleT.ToString("F1")+" maxSpeedFraction="+mx.ToString("F2"));
  }
  static Vec3 Vec3toHome(){ return new Vec3(0,0,0); }
}
