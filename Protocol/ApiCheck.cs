using System;
using System.Reflection;
class ApiCheck {
 public static int Main(string[] args){
  var m=Assembly.LoadFrom(args[0]).ManifestModule;
  for(int i=1;;i++){
   MemberInfo member;
   try{member=m.ResolveMember(0x0a000000+i);}
   catch(ArgumentOutOfRangeException){break;}
   catch(ArgumentException){continue;}
   if(member.DeclaringType==typeof(string)&&member.Name=="Split"){
    Console.WriteLine(member);
    if(!((MethodInfo)member).GetParameters()[0].ParameterType.IsArray)return 1;
   }
  }
  Console.WriteLine("PASS Framework Split overloads");return 0;
 }
}
