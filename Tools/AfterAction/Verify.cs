using Debrief;
using System;
class Verify
{
    static int checks;
    static void Check(bool ok,string label){if(!ok)throw new Exception(label);checks++;}
    static void Main()
    {
        var r=new Report{id="first",title="Test",required=1,goals=1};
        r.Evaluate();Check(r.Accuracy==0 && r.Misses==0 && r.medals==0,"no shots");
        r.shots=3;r.Evaluate();Check(r.Misses==3 && r.Accuracy==0 && r.timing==0,"failed/all missed");
        var shot=new ShotScore();
        r.Hit(shot,200,80,true,true,false,true);
        r.Hit(shot,400,100,true,false,true,true);
        Check(r.successful==1 && r.hits==2 && r.Misses==2 && r.Average==300 && r.damage==180,"penetration");
        r.Hit(new ShotScore(),150,60,false,false,false,false);
        r.Hit(new ShotScore(),50,25,false,false,false,true);
        r.success=true;r.done=r.achieved=1;r.Evaluate();
        Check(r.Accuracy==1 && r.HeadRatio==.5f && r.Points==1000 && r.Grade=="S+","perfect");
        int mask=r.medals;r.Evaluate();Check(mask==r.medals && (mask&32)!=0,"medal");
        var history=new Archive();Check(history.Add(r) && !history.Add(r) && r.unlocked==r.medals,"duplicate");
        var repeat=new Report{id="repeat",medals=r.medals};history.Add(repeat);Check(repeat.unlocked==0,"no second unlock");
        for(int i=0;i<100;i++)history.Add(new Report{id=i.ToString()});
        Check(history.recent.Count==20 && history.bestDistance==400 && history.bestScore==1000,"bounded");
        var grades=new[]{"D","C","B","A","S","S+"};int[] limits={0,500,700,800,900,950};
        for(int i=0;i<limits.Length;i++)
        {
            Check(Report.GradeFor(limits[i])==grades[i],"lower");
            if(i>0)Check(Report.GradeFor(limits[i]-1)==grades[i-1],"upper");
        }
        var survival=new Report{openCombat=true,survival=true,waves=10,alarms=1,detections=45};survival.Evaluate();
        Check(survival.stealth==200 && survival.objectives==350,"survival");
        for(int i=0;i<100000;i++)
        {
            survival.shots++;
            var f=new ShotScore();
            if(i%5!=0)for(int j=0;j<=i%3;j++)survival.Hit(f,10,20,false,false,false,true);
            if(survival.Accuracy>1)throw new Exception("accuracy");
        }
        survival.Evaluate();Check(survival.successful==80000 && survival.Points<=1000,"long mission");
        Console.WriteLine(checks+" checks passed / "+survival.shots+" shots / "+survival.hits+" impacts");
    }
}
