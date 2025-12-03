## Prerequisites

Before running the project, ensure you have the following installed:

1.  **Git Large File Storage (LFS)**
    * Required to download the ONNX model files.
    * Without LFS, the `model_quantized.onnx` file will be downloaded as a tiny pointer file, causing the application to crash.
    * **Installation:** [Download Git LFS](https://git-lfs.com/) or run:
        ```bash
        git lfs install
        git lfs pull
        ```

2.  **.NET SDK**
    * Required to build and run the C# application.
    * Make sure to install the SDK version corresponding to the project's target framework (e.g., .NET 8.0 or newer).
    * **Download:** [.NET SDK](https://dotnet.microsoft.com/download)
