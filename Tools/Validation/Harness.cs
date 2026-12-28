using System; using System.Collections.Generic; using GoFaCell.Core;
class H {
  static string D(double[] q){ string s=""; foreach(var v in q) s+=(v/GoFaModel.Rad).ToString("F1").PadLeft(8); return s; }
  static void Main(){
    // FK check against CAD (flange face centre at CAD x=888,z=1297 => unity (0.888,1.297,0))
    var f=GoFaModel.Tcp(GoFaModel.ZeroQ(), GoFaModel.FlangeOffset);
    Console.WriteLine("Zero pose flange centre: "+f.P+"  expected (0.8880, 1.2970, 0.0000)");
    // J2 +30deg should lean forward (flange x increases less/ y?), J5 +90 => flange axis points down
    double[] q=new double[6]; q[4]=90*GoFaModel.Rad; var t=GoFaModel.Tcp(q,0.241); Console.WriteLine("J5=90: tool X axis="+t.R.Col0+" (expect (0,-1,0))");
    q=new double[6]; q[0]=30*GoFaModel.Rad; t=GoFaModel.Tcp(q,0.241); Console.WriteLine("J1=+30: tcp="+t.P+" (CAD +Z rot: x->y_cad => Unity +z)");
    q=new double[6]; q[2]=60*GoFaModel.Rad; t=GoFaModel.Tcp(q,0.241); Console.WriteLine("J3=+60: tcp="+t.P+" (forearm bends down => y lower)");
    var lay=typeof(CellLayout);
    Vec3 jaw=new Vec3(1,0,0);
    double[] seed=new double[]{0,0.4,0.4,0,0.8,0};
    Func<Vec3,Vec3> R=CellLayout.ToRobot;
    var targets=new List<KeyValuePair<string,Vec3>>();
    targets.Add(new KeyValuePair<string,Vec3>("pick",CellLayout.PickCenter));
    targets.Add(new KeyValuePair<string,Vec3>("pickAbove",CellLayout.PickCenter+new Vec3(0,CellLayout.ApproachHeight,0)));
    for(int c=0;c<9;c++){ targets.Add(new KeyValuePair<string,Vec3>("place"+c,CellLayout.PlaceCenter(c))); targets.Add(new KeyValuePair<string,Vec3>("placeAbove"+c,CellLayout.PlaceCenter(c)+new Vec3(0,CellLayout.ApproachHeight,0))); }
    targets.Add(new KeyValuePair<string,Vec3>("mid",new Vec3(0.55,1.0,0.0)));
    targets.Add(new KeyValuePair<string,Vec3>("midlow",new Vec3(0.45,0.9,0.0)));
    foreach(var kv in targets){
      var r=GoFaModel.SolveToolDown(R(kv.Value),jaw,seed,CellLayout.TcpOffset);
      Console.WriteLine(kv.Key.PadRight(12)+kv.Value+" ok="+r.Converged+" it="+r.Iterations+" perr="+r.PosErr.ToString("E1")+" q="+D(r.Q));
    }
  }
}
