using System;
using System.Collections.Generic;
using System.Runtime.Versioning;
using System.Threading;

[SupportedOSPlatform("windows")]
class SpaceInvaders
{
    // Dimensiones del juego
    const int ANCHO = 50;
    const int ALTO_PANTALLA = 24; // Reducido para caber bien en ventana

    // Jugador
    static int playerX;
    const int PLAYER_Y = 18;
    static int vidas = 3;
    static int puntuacion = 0;
    static int mejorPuntuacion = 0;
    static int nivel = 1;

    // Disparos
    static List<(int x, int y)> disparosJugador = new List<(int, int)>();
    static List<(int x, int y)> disparosEnemigos = new List<(int, int)>();

    // Enemigos
    static List<(int x, int y, int tipo, bool vivo)> enemigos = new List<(int, int, int, bool)>();
    static int direccionEnemigos = 1;
    static int frameMovimiento = 0;
    static int framesParaMover = 30;

    // Escudos
    static List<(int x, int y, int resistencia)> escudos = new List<(int, int, int)>();

    // UFO
    static int? ufoX = null;

    // Estado
    static bool gameOver = false;
    static bool enMenu = true;
    static bool pausa = false;
    static Random random = new Random();

    // Animación
    static int frameAnimacion = 0;
    static bool animacionFrame = false;

    static void Main(string[] args)
    {
        Console.CursorVisible = false;

        // IMPORTANTE: Buffer exactamente igual a ventana para evitar scroll
        try
        {
            Console.SetWindowSize(ANCHO + 4, ALTO_PANTALLA);
            Console.SetBufferSize(ANCHO + 4, ALTO_PANTALLA);
        }
        catch { }

        while (true)
        {
            if (enMenu)
                MostrarMenu();
            else
                Jugar();
        }
    }

    static void MostrarMenu()
    {
        Console.Clear();

        // Dibujar menú estático sin animación de refresco constante
        DibujarMenuEstatico();

        // Esperar input
        while (enMenu)
        {
            if (Console.KeyAvailable)
            {
                var tecla = Console.ReadKey(true);
                if (tecla.Key == ConsoleKey.Spacebar)
                {
                    enMenu = false;
                    InicializarJuego();
                    return;
                }
                else if (tecla.Key == ConsoleKey.Escape)
                {
                    Environment.Exit(0);
                }
            }

            // Solo animar invasores, no redibujar todo
            AnimarInvasoresMenu();
            Thread.Sleep(300);
        }
    }

    static void DibujarMenuEstatico()
    {
        Console.SetCursorPosition(0, 0);
        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine("  +=================================================+");
        Console.WriteLine("  |                                                 |");
        Console.WriteLine("  |         SPACE        INVADERS                   |");
        Console.WriteLine("  |                                                 |");
        Console.WriteLine("  +=================================================+");

        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.SetCursorPosition(15, 6);
        Console.WriteLine("     ▄▄████▄▄");
        Console.SetCursorPosition(15, 7);
        Console.WriteLine("   ▄██▀    ▀██▄");
        Console.SetCursorPosition(15, 8);
        Console.WriteLine("  ▄█▄ ▄▄██▄▄ ▄█▄");
        Console.SetCursorPosition(15, 9);
        Console.WriteLine(" ▄███ ███████ ███▄");
        Console.SetCursorPosition(15, 10);
        Console.WriteLine("▄████▄███████▄████▄");
        Console.SetCursorPosition(15, 11);
        Console.WriteLine("    ▀▀▀     ▀▀▀");

        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.SetCursorPosition(10, 14);
        Console.WriteLine("+==========================================+");
        Console.SetCursorPosition(10, 15);
        Console.WriteLine("|                                          |");
        Console.SetCursorPosition(10, 16);
        Console.WriteLine("|     [ESPACIO] Iniciar Juego              |");
        Console.SetCursorPosition(10, 17);
        Console.WriteLine("|                                          |");
        Console.SetCursorPosition(10, 18);
        Console.WriteLine("|     [←][→] Mover nave                    |");
        Console.SetCursorPosition(10, 19);
        Console.WriteLine("|     [ESPACIO] Disparar                   |");
        Console.SetCursorPosition(10, 20);
        Console.WriteLine("|     [P] Pausa  [ESC] Salir               |");
        Console.SetCursorPosition(10, 21);
        Console.WriteLine("|                                          |");

        if (mejorPuntuacion > 0)
        {
            Console.SetCursorPosition(10, 22);
            Console.WriteLine($"|     Mejor: {mejorPuntuacion,5}                           |");
        }
        else
        {
            Console.SetCursorPosition(10, 22);
            Console.WriteLine("|                                          |");
        }

        Console.SetCursorPosition(10, 23);
        Console.WriteLine("+==========================================+");
    }

    static void AnimarInvasoresMenu()
    {
        // Solo redibujar la línea de invasores, no toda la pantalla
        Console.SetCursorPosition(15, 20);
        Console.ForegroundColor = (ConsoleColor)((frameAnimacion % 5) + 10);
        if (frameAnimacion % 2 == 0)
            Console.Write("  ◄■■► ◄■■► ◄■■►  ");
        else
            Console.Write("  ◄▄▄► ◄▄▄► ◄▄▄►  ");
        frameAnimacion++;
    }

    static void InicializarJuego()
    {
        playerX = ANCHO / 2;
        vidas = 3;
        puntuacion = 0;
        nivel = 1;
        gameOver = false;
        pausa = false;

        GenerarNivel();
    }

    static void GenerarNivel()
    {
        enemigos.Clear();
        disparosJugador.Clear();
        disparosEnemigos.Clear();
        escudos.Clear();
        ufoX = null;

        // Formación de enemigos (5 filas x 8 columnas)
        int inicioX = 6;
        int inicioY = 2 + (nivel - 1);

        for (int fila = 0; fila < 5; fila++)
        {
            for (int col = 0; col < 8; col++)
            {
                int tipo = fila / 2;
                enemigos.Add((inicioX + col * 5, inicioY + fila * 2, tipo, true));
            }
        }

        // Escudos (4 escudos)
        for (int i = 0; i < 4; i++)
        {
            int escudoX = 6 + i * 12;
            for (int y = 0; y < 3; y++)
            {
                for (int x = 0; x < 5; x++)
                {
                    if (!(y == 2 && (x == 1 || x == 3)))
                        escudos.Add((escudoX + x, 15 + y, 4));
                }
            }
        }

        framesParaMover = Math.Max(5, 30 - (nivel - 1) * 3);
    }

    static void Jugar()
    {
        DateTime ultimoFrame = DateTime.Now;

        while (!gameOver)
        {
            ProcesarInput();

            if (!pausa)
            {
                ActualizarJuego();
            }

            Dibujar();

            var tiempoFrame = DateTime.Now - ultimoFrame;
            int delay = Math.Max(0, 33 - (int)tiempoFrame.TotalMilliseconds);
            Thread.Sleep(delay);
            ultimoFrame = DateTime.Now;
        }

        if (puntuacion > mejorPuntuacion)
            mejorPuntuacion = puntuacion;

        PantallaGameOver();
    }

    static void ProcesarInput()
    {
        while (Console.KeyAvailable)
        {
            var tecla = Console.ReadKey(true);

            switch (tecla.Key)
            {
                case ConsoleKey.LeftArrow:
                    if (!pausa && playerX > 2) playerX -= 2;
                    break;
                case ConsoleKey.RightArrow:
                    if (!pausa && playerX < ANCHO - 4) playerX += 2;
                    break;
                case ConsoleKey.Spacebar:
                    if (!pausa && disparosJugador.Count < 3)
                        disparosJugador.Add((playerX + 1, PLAYER_Y - 1));
                    break;
                case ConsoleKey.P:
                    pausa = !pausa;
                    break;
                case ConsoleKey.Escape:
                    enMenu = true;
                    gameOver = true;
                    return;
            }
        }
    }

    static void ActualizarJuego()
    {
        frameAnimacion++;
        animacionFrame = (frameAnimacion % 20) < 10;
        frameMovimiento++;

        // Mover enemigos
        if (frameMovimiento >= framesParaMover)
        {
            frameMovimiento = 0;

            bool tocaBorde = false;

            foreach (var enemigo in enemigos)
            {
                if (!enemigo.vivo) continue;

                int nuevaX = enemigo.x + direccionEnemigos;
                if (nuevaX <= 0 || nuevaX >= ANCHO - 3)
                {
                    tocaBorde = true;
                    break;
                }
            }

            if (tocaBorde)
            {
                direccionEnemigos *= -1;
                for (int i = 0; i < enemigos.Count; i++)
                {
                    var e = enemigos[i];
                    enemigos[i] = (e.x, e.y + 1, e.tipo, e.vivo);

                    if (e.y + 1 >= PLAYER_Y - 1)
                    {
                        gameOver = true;
                        return;
                    }
                }
            }
            else
            {
                for (int i = 0; i < enemigos.Count; i++)
                {
                    var e = enemigos[i];
                    enemigos[i] = (e.x + direccionEnemigos, e.y, e.tipo, e.vivo);
                }
            }
        }

        // Mover disparos jugador
        for (int i = disparosJugador.Count - 1; i >= 0; i--)
        {
            var d = disparosJugador[i];
            disparosJugador[i] = (d.x, d.y - 1);

            if (disparosJugador[i].y < 0)
            {
                disparosJugador.RemoveAt(i);
                continue;
            }

            for (int j = 0; j < enemigos.Count; j++)
            {
                var e = enemigos[j];
                if (!e.vivo) continue;

                if (Math.Abs(d.x - e.x) <= 2 && Math.Abs(d.y - e.y) <= 1)
                {
                    enemigos[j] = (e.x, e.y, e.tipo, false);
                    disparosJugador.RemoveAt(i);
                    int puntos = (3 - e.tipo) * 10;
                    puntuacion += puntos;
                    break;
                }
            }
        }

        // Colisión disparos con escudos
        for (int i = disparosJugador.Count - 1; i >= 0; i--)
        {
            var d = disparosJugador[i];
            for (int j = escudos.Count - 1; j >= 0; j--)
            {
                var s = escudos[j];
                if (d.x == s.x && d.y == s.y)
                {
                    escudos[j] = (s.x, s.y, s.resistencia - 1);
                    disparosJugador.RemoveAt(i);
                    if (escudos[j].resistencia <= 0)
                        escudos.RemoveAt(j);
                    break;
                }
            }
        }

        // Enemigos disparan
        if (random.Next(100) < (2 + nivel))
        {
            List<int> columnas = new List<int>();
            for (int col = 0; col < 8; col++)
            {
                int masBajo = -1;
                int yMasBajo = -1;
                for (int i = 0; i < enemigos.Count; i++)
                {
                    if (enemigos[i].vivo && enemigos[i].x / 5 == col && enemigos[i].y > yMasBajo)
                    {
                        yMasBajo = enemigos[i].y;
                        masBajo = i;
                    }
                }
                if (masBajo != -1) columnas.Add(masBajo);
            }

            if (columnas.Count > 0)
            {
                var tirador = enemigos[columnas[random.Next(columnas.Count)]];
                disparosEnemigos.Add((tirador.x, tirador.y + 1));
            }
        }

        // Mover disparos enemigos
        for (int i = disparosEnemigos.Count - 1; i >= 0; i--)
        {
            var d = disparosEnemigos[i];
            disparosEnemigos[i] = (d.x, d.y + 1);

            if (disparosEnemigos[i].y >= ALTO_PANTALLA - 2)
            {
                disparosEnemigos.RemoveAt(i);
                continue;
            }

            if (d.y == PLAYER_Y && Math.Abs(d.x - playerX) <= 2)
            {
                vidas--;
                disparosEnemigos.RemoveAt(i);
                if (vidas <= 0)
                {
                    gameOver = true;
                    return;
                }
                continue;
            }

            for (int j = escudos.Count - 1; j >= 0; j--)
            {
                var s = escudos[j];
                if (d.x == s.x && d.y == s.y)
                {
                    escudos[j] = (s.x, s.y, s.resistencia - 1);
                    disparosEnemigos.RemoveAt(i);
                    if (escudos[j].resistencia <= 0)
                        escudos.RemoveAt(j);
                    break;
                }
            }
        }

        // UFO
        if (ufoX == null && random.Next(1000) < 5)
        {
            ufoX = -5;
        }

        if (ufoX != null)
        {
            ufoX += 1;
            if (ufoX > ANCHO + 5)
                ufoX = null;

            for (int i = disparosJugador.Count - 1; i >= 0; i--)
            {
                var d = disparosJugador[i];
                if (ufoX != null && Math.Abs(d.x - ufoX.Value) <= 3 && d.y == 1)
                {
                    puntuacion += random.Next(1, 4) * 50;
                    ufoX = null;
                    disparosJugador.RemoveAt(i);
                    break;
                }
            }
        }

        // Verificar victoria
        bool quedanEnemigos = false;
        foreach (var e in enemigos)
            if (e.vivo) { quedanEnemigos = true; break; }

        if (!quedanEnemigos)
        {
            nivel++;
            GenerarNivel();
        }
    }

    static void Dibujar()
    {
        // Limpiar pantalla completamente primero
        Console.SetCursorPosition(0, 0);

        // Línea 0: Cabecera superior
        Console.ForegroundColor = ConsoleColor.White;
        Console.WriteLine("+==================================================+");

        // Línea 1: Score
        Console.Write("| SCORE: ");
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.Write($"{puntuacion,6}");
        Console.ForegroundColor = ConsoleColor.White;
        Console.Write(" HI: ");
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.Write($"{mejorPuntuacion,6}");
        Console.ForegroundColor = ConsoleColor.White;
        Console.Write(" LIVES: ");
        Console.ForegroundColor = ConsoleColor.Green;
        for (int i = 0; i < vidas; i++) Console.Write("A ");
        for (int i = vidas; i < 3; i++) Console.Write("  ");
        Console.ForegroundColor = ConsoleColor.White;
        Console.Write($" LVL:{nivel,2}|");
        Console.WriteLine();

        // Línea 2: Separador
        Console.WriteLine("+==================================================+");

        // Área de juego (líneas 3 a 20)
        for (int y = 0; y < 18; y++)
        {
            DibujarLineaJuego(y);
        }

        // Línea 21: Suelo
        Console.ForegroundColor = ConsoleColor.Green;
        Console.Write("=");
        for (int x = 0; x < ANCHO; x++) Console.Write("=");
        Console.WriteLine("=|");

        // Línea 22: Controles
        Console.ForegroundColor = ConsoleColor.Gray;
        Console.WriteLine("| [←][→]Mover [ESPACIO]Disparar [P]Pausa [ESC]Menu |");

        // Línea 23: Borde inferior
        Console.ForegroundColor = ConsoleColor.White;
        Console.WriteLine("+==================================================+");

        if (pausa)
        {
            Console.SetCursorPosition(ANCHO / 2 - 3, 12);
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.Write("[PAUSA]");
        }
    }

    static void DibujarLineaJuego(int y)
    {
        // Crear buffer para esta línea
        char[] linea = new char[ANCHO];
        ConsoleColor[] colorLinea = new ConsoleColor[ANCHO];

        for (int x = 0; x < ANCHO; x++)
        {
            linea[x] = ' ';
            colorLinea[x] = ConsoleColor.Black;
        }

        // Estrellas de fondo (algunas líneas)
        if (y % 4 == 0)
        {
            int sx = ((y + frameAnimacion) * 7) % ANCHO;
            if (sx >= 0 && sx < ANCHO)
            {
                linea[sx] = '.';
                colorLinea[sx] = ConsoleColor.DarkGray;
            }
        }

        // UFO (línea 1)
        if (y == 1 && ufoX != null)
        {
            int ux = ufoX.Value;
            string ufo = "<()()>";
            for (int i = 0; i < ufo.Length; i++)
            {
                if (ux + i >= 0 && ux + i < ANCHO)
                {
                    linea[ux + i] = ufo[i];
                    colorLinea[ux + i] = ConsoleColor.Red;
                }
            }
        }

        // Enemigos
        foreach (var e in enemigos)
        {
            if (!e.vivo) continue;
            if (y >= e.y && y < e.y + 2)
            {
                string[] sprite = GetSpriteEnemigo(e.tipo, animacionFrame);
                int dy = y - e.y;
                for (int dx = 0; dx < sprite[dy].Length; dx++)
                {
                    int px = e.x + dx;
                    if (px >= 0 && px < ANCHO && sprite[dy][dx] != ' ')
                    {
                        linea[px] = sprite[dy][dx];
                        colorLinea[px] = e.tipo switch
                        {
                            0 => ConsoleColor.Cyan,
                            1 => ConsoleColor.Magenta,
                            _ => ConsoleColor.Green
                        };
                    }
                }
            }
        }

        // Escudos
        foreach (var s in escudos)
        {
            if (s.y == y && s.x >= 0 && s.x < ANCHO)
            {
                linea[s.x] = '█';
                colorLinea[s.x] = s.resistencia switch
                {
                    4 => ConsoleColor.Green,
                    3 => ConsoleColor.DarkGreen,
                    2 => ConsoleColor.Yellow,
                    _ => ConsoleColor.Red
                };
            }
        }

        // Disparos jugador
        foreach (var d in disparosJugador)
        {
            if (d.y == y && d.x >= 0 && d.x < ANCHO)
            {
                linea[d.x] = '|';
                colorLinea[d.x] = ConsoleColor.Yellow;
            }
        }

        // Disparos enemigos
        foreach (var d in disparosEnemigos)
        {
            if (d.y == y && d.x >= 0 && d.x < ANCHO)
            {
                linea[d.x] = 'v';
                colorLinea[d.x] = ConsoleColor.Red;
            }
        }

        // Jugador (líneas 18-19)
        if (y == PLAYER_Y - 3)
        {
            string naveSuperior = " ▄▄▄ ";
            for (int dx = 0; dx < naveSuperior.Length; dx++)
            {
                int px = playerX + dx - 2;
                if (px >= 0 && px < ANCHO && naveSuperior[dx] != ' ')
                {
                    linea[px] = naveSuperior[dx];
                    colorLinea[px] = ConsoleColor.Green;
                }
            }
        }
        if (y == PLAYER_Y - 2)
        {
            string naveInferior = "▄███▄";
            for (int dx = 0; dx < naveInferior.Length; dx++)
            {
                int px = playerX + dx - 2;
                if (px >= 0 && px < ANCHO && naveInferior[dx] != ' ')
                {
                    linea[px] = naveInferior[dx];
                    colorLinea[px] = ConsoleColor.Green;
                }
            }
        }

        // Renderizar línea
        Console.ForegroundColor = ConsoleColor.White;
        Console.Write("|");
        for (int x = 0; x < ANCHO; x++)
        {
            Console.ForegroundColor = colorLinea[x];
            Console.Write(linea[x]);
        }
        Console.ForegroundColor = ConsoleColor.White;
        Console.WriteLine("|");
    }

    static string[] GetSpriteEnemigo(int tipo, bool frame)
    {
        return tipo switch
        {
            0 => frame ? new string[] { " ▄▄ ", "▄▀▀▄" }
                       : new string[] { " ▄▄ ", "▄▄▀▄" },
            1 => frame ? new string[] { "▄▀▀▄", " ▀▀ " }
                       : new string[] { "▄▄▀▄", " ▀▀ " },
            _ => frame ? new string[] { " ▄▄ ", "▄▄▄▄" }
                       : new string[] { " ▄▄ ", "▄▀▀▄" }
        };
    }

    static void PantallaGameOver()
    {
        Console.Clear();

        Console.ForegroundColor = ConsoleColor.Red;
        Console.SetCursorPosition(0, 0);
        Console.WriteLine();
        Console.WriteLine("  +====================================================+");
        Console.WriteLine("  |                                                    |");
        Console.WriteLine("  |           G A M E   O V E R                        |");
        Console.WriteLine("  |                                                    |");
        Console.WriteLine("  +====================================================+");
        Console.WriteLine($"  |     Puntuacion final: {puntuacion,6}                         |");
        Console.WriteLine($"  |     Nivel alcanzado: {nivel,3}                             |");
        Console.WriteLine("  |                                                    |");

        if (puntuacion == mejorPuntuacion && puntuacion > 0)
        {
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine("  |           *** NUEVO RECORD ***                     |");
            Console.ForegroundColor = ConsoleColor.Red;
        }

        Console.WriteLine($"  |     Mejor puntuacion: {mejorPuntuacion,6}                         |");
        Console.WriteLine("  |                                                    |");
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("  +====================================================+");
        Console.WriteLine("  |  [ESPACIO] Jugar de nuevo                          |");
        Console.WriteLine("  |  [M] Menu principal                                  |");
        Console.WriteLine("  |  [ESC] Salir                                         |");
        Console.WriteLine("  +====================================================+");

        while (true)
        {
            if (Console.KeyAvailable)
            {
                var tecla = Console.ReadKey(true);
                if (tecla.Key == ConsoleKey.Spacebar)
                {
                    InicializarJuego();
                    return;
                }
                else if (tecla.Key == ConsoleKey.M)
                {
                    enMenu = true;
                    return;
                }
                else if (tecla.Key == ConsoleKey.Escape)
                {
                    Environment.Exit(0);
                }
            }
            Thread.Sleep(50);
        }
    }
}