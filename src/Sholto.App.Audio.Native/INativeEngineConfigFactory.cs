namespace Sholto.App.Audio.Native;

/// <summary>Builds what <c>sh_engine_create</c> is given.</summary>
internal interface INativeEngineConfigFactory
{
    sh_engine_config Create();
}
