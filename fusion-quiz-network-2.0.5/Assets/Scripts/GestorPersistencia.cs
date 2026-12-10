using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using TMPro;
using UnityEngine;

[Serializable]
public class Usuario
{
    public string nombre;
    public string passwordHash;
    public int puntuacion;
    public int nivel;
}

[Serializable]
public class BaseDeDatosLocal
{
    public List<Usuario> usuarios = new List<Usuario>();
}

public class GestorPersistencia : MonoBehaviour
{
    [Header("UI Inputs (Conectar en el Inspector)")]
    public TMP_InputField inputUsuario;
    public TMP_InputField inputPassword;
    public TMP_Text textoEstado;

    private string rutaArchivo;
    private BaseDeDatosLocal db;
    private Usuario usuarioActual;

    void Start()
    {
        rutaArchivo = Application.persistentDataPath + "/usuarios_db.json";
        CargarBaseDeDatos();

        string ultimoUsuario = PlayerPrefs.GetString("SesionActiva", "");
        if (!string.IsNullOrEmpty(ultimoUsuario))
        {
            usuarioActual = db.usuarios.Find(u => u.nombre == ultimoUsuario);
            if (usuarioActual != null)
            {
                if (FusionConnector.Instance != null)
                    FusionConnector.Instance.LocalPlayerName = usuarioActual.nombre;

                if (textoEstado != null)
                    textoEstado.text = $"Sesión restaurada: {usuarioActual.nombre} | Nivel: {usuarioActual.nivel} | Puntos: {usuarioActual.puntuacion}";
            }
        }
    }

    public void Registrar()
    {
        string user = inputUsuario != null ? inputUsuario.text.Trim() : "";
        string pass = inputPassword != null ? inputPassword.text : "";

        if (string.IsNullOrEmpty(user) || string.IsNullOrEmpty(pass))
        {
            if (textoEstado != null) textoEstado.text = "Rellena usuario y contraseña.";
            return;
        }

        if (db.usuarios.Exists(u => u.nombre == user))
        {
            if (textoEstado != null) textoEstado.text = "El usuario ya existe.";
            return;
        }

        Usuario nuevo = new Usuario
        {
            nombre = user,
            passwordHash = HashSHA256(pass),
            puntuacion = 0,
            nivel = 1
        };

        db.usuarios.Add(nuevo);
        GuardarBaseDeDatos();
        if (textoEstado != null) textoEstado.text = $"Usuario {user} registrado con éxito.";
    }

    public void Login()
    {
        string user = inputUsuario != null ? inputUsuario.text.Trim() : "";
        string pass = inputPassword != null ? inputPassword.text : "";
        string hash = HashSHA256(pass);

        Usuario encontrado = db.usuarios.Find(u => u.nombre == user && u.passwordHash == hash);
        if (encontrado != null)
        {
            usuarioActual = encontrado;
            PlayerPrefs.SetString("SesionActiva", user);
            PlayerPrefs.Save();

            if (FusionConnector.Instance != null)
                FusionConnector.Instance.LocalPlayerName = user;

            if (textoEstado != null)
                textoEstado.text = $"Bienvenido {user} | Nivel: {usuarioActual.nivel} | Puntos: {usuarioActual.puntuacion}";
        }
        else
        {
            if (textoEstado != null) textoEstado.text = "Credenciales incorrectas.";
        }
    }

    public void GuardarPuntuacionPartida(int puntosGanados)
    {
        if (usuarioActual == null) return;

        usuarioActual.puntuacion += puntosGanados;
        usuarioActual.nivel = Mathf.Max(1, (usuarioActual.puntuacion / 200) + 1);
        GuardarBaseDeDatos();

        if (textoEstado != null)
            textoEstado.text = $"{usuarioActual.nombre} | Nivel: {usuarioActual.nivel} | Puntos acumulados: {usuarioActual.puntuacion}";
    }

    public void CerrarSesion()
    {
        usuarioActual = null;
        PlayerPrefs.DeleteKey("SesionActiva");
        if (FusionConnector.Instance != null)
            FusionConnector.Instance.LocalPlayerName = string.Empty;

        if (textoEstado != null) textoEstado.text = "Sesión cerrada.";
    }

    private void GuardarBaseDeDatos()
    {
        string json = JsonUtility.ToJson(db, true);
        File.WriteAllText(rutaArchivo, json);
    }

    private void CargarBaseDeDatos()
    {
        if (File.Exists(rutaArchivo))
        {
            string json = File.ReadAllText(rutaArchivo);
            db = JsonUtility.FromJson<BaseDeDatosLocal>(json);
            if (db == null) db = new BaseDeDatosLocal();
        }
        else
        {
            db = new BaseDeDatosLocal();
        }
    }

    private string HashSHA256(string texto)
    {
        using (SHA256 sha256 = SHA256.Create())
        {
            byte[] bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(texto));
            return BitConverter.ToString(bytes).Replace("-", "").ToLower();
        }
    }
}