using System;
using System.IO;
using System.Reflection;
using System.Collections.ObjectModel;
using DesktopTasks.Models;
using DesktopTasks.Windows;
class Check {
 [STAThread] static void Main() {
  string root = Path.Combine(Path.GetTempPath(), "desktop-tasks-check-" + Guid.NewGuid());
  Environment.SetEnvironmentVariable("APPDATA", root);
  string dir = Path.Combine(root, "DesktopTasks"); Directory.CreateDirectory(dir);
  string file = Path.Combine(dir, "tasks.json");
  File.WriteAllText(file, "[{\"Id\":\"f824c320-abd2-43be-90da-8d1288251b44\",\"Title\":\"中文测试\",\"Description\":\"开始\",\"IsCompleted\":false,\"ExtraAgentField\":\"保留\"}]");
  var window = new DesktopOverlay(dir); var type = typeof(DesktopOverlay);
  void Invoke(string name) => type.GetMethod(name, BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(window, null);
  Func<ObservableCollection<TaskItem>> tasks = () => (ObservableCollection<TaskItem>)type.GetField("_tasks", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(window)!;
  if (tasks()[0].Title != "中文测试") throw new Exception("初始读取失败");
  File.WriteAllText(file, "[{\"Id\":\"f824c320-abd2-43be-90da-8d1288251b44\",\"Title\":\"中文测试\",\"Description\":\"进度已更新\",\"IsCompleted\":false,\"ExtraAgentField\":\"保留\"}]");
  Invoke("ReloadExternalChanges");
  if (tasks()[0].Description != "进度已更新") throw new Exception("外部更新未读取");
  tasks()[0].IsCompleted = true; Invoke("SaveTasks"); string saved = File.ReadAllText(file);
  if (!saved.Contains("\"IsCompleted\": true") || !saved.Contains("ExtraAgentField")) throw new Exception("完成状态或扩展字段保存失败");
  File.WriteAllText(file, "[{\"Title\":\"外部修改\"}]");
  try { Invoke("SaveTasksChecked"); throw new Exception("未阻止覆盖"); }
  catch (TargetInvocationException e) when (e.InnerException is InvalidOperationException) { }
  if (File.ReadAllText(file) != "[{\"Title\":\"外部修改\"}]") throw new Exception("外部更新被覆盖");
  Console.WriteLine("PASS: 中文读取、外部更新、完成保存、保留扩展字段、冲突不覆盖");
 }
}
