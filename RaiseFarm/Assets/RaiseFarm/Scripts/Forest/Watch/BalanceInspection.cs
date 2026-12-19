#if UNITY_EDITOR
using System;
using System.IO;
using System.Collections;
using UnityEngine;
namespace RaiseFarm.Forest
{
    public static partial class FieldInspection
    {
        public static void SeasonTable()
        {
            foreach(string bot in new[]{"Full","Farm","Guard","Idle"}){
                var days=File.ReadAllLines("Evidence/balance/"+bot+".csv");
                Check(days.Length==31,"30 nights "+bot);
                int wins=0,battles=0;
                for(int i=1;i<=30;i++){
                    var row=days[i].Split(',');
                    Check(Value(row[0])==i && Value(row[9])==0 && Value(row[3])>=0 && Value(row[3])<=38,"night "+bot+" "+i);
                    if(bot=="Idle")Check(Value(row[6])==0 && Value(row[7])==0 && Value(row[8])==0,"idle controls");
                    if(row[2]=="rest")continue;
                    battles++;
                    if(row[2]=="win")wins++;else Check(row[2]=="loss","invalid result");
                }
                Check(battles>0,"no contest");
                double rate=wins/(double)battles;
                if(bot=="Idle")Check(rate<=.2,"idle rate "+rate);
                if(bot=="Full")Check(rate>=.7 && rate<=.95,"full rate "+rate);
            }
            var ages=File.ReadAllLines("Evidence/balance/ages.csv");
            Check(ages.Length==9,"seven ages then ending");
            double total=Value(ages[8].Split(',')[1]);
            Check(total>0 && ages[8].StartsWith("ending,"),"no ending");
            for(int i=0;i<7;i++){
                Check(Value(ages[i+1].Split(',')[0])==i,"missing era");
                double duration=Value(ages[i+2].Split(',')[1])-Value(ages[i+1].Split(',')[1]);
                Check(duration>0 && duration/total<=.35,"era share "+i+" "+duration/total);
            }
        }
    }
}
#endif
