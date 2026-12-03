using System;

// Perfil de un niño (tabla profiles). Los nombres coinciden con las columnas, así los lee JsonUtility.
[Serializable]
public class Perfil
{
    public string id;
    public string name;
    public string last_name;
    public int age;
    public string dni;
}

[Serializable]
public class ListaDePerfiles
{
    public Perfil[] items;
}
