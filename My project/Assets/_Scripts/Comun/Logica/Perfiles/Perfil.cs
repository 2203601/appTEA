using System;

// Perfil de un niño (tabla profiles). Los nombres coinciden con las columnas, así los lee JsonUtility.
[Serializable]
public class Perfil
{
    public string id;
    public string name;
    public string last_name;
    public string birth_date;   // 2018-03-15; la edad se calcula
    public string dni;
}

[Serializable]
public class ListaDePerfiles
{
    public Perfil[] items;
}
