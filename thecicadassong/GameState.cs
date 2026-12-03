using System;
using System.Collections.Generic;
using System.Text;
using System.Media;
namespace thecicadassong;

public class GameState
{
    public string PlayerName { get; set; } = "";
    public string CurrentSceneId { get; set; } = "prologue";
    public GameClock Clock { get; } = new GameClock(); //запуск таймера
    public int Will { get; set; } = 10;//Воля
    public int Faith { get; set; } = 0;//Вера
    public int Theories { get; set; } = 0;//Теории
    public int Pos { get; set; } = 0;
    public string Bg { get; set; } = "";
    public string SprL { get; set; } = "";
    public string SprR { get; set; } = "";
    public List<int> OpenQuestions { get; set; } = new();
    public string SavedAt { get; set; } = "";
    public Dictionary<string, int> Trust { get; set; } = new();
    public Dictionary<string, int> Flags { get; set; } = new();   //развилки, влияющие на сюжет
}
