// Only a QA fixture: explicitly reports CPU fallback, without pretending to be CUDA.
class FallbackGpu413 {static int Main(){System.Console.Error.WriteLine("Please compile with -DSHERPA_ONNX_ENABLE_GPU=ON. Fallback to cpu!");return 2;}}
