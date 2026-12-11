using Xunit;

// Cada clase abre su propia ventana de la app; a la vez se quitaban el foco (Esc y teclado iban a otra ventana).
[assembly: CollectionBehavior(DisableTestParallelization = true)]
