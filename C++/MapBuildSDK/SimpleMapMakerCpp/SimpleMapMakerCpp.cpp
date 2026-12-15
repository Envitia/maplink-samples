#include <MapLink.h>
#include <tslmapbuildproject.h>

#include <exception>
#include <filesystem>
#include <iostream>
#include <string>

static void printErrorStack()
{
  int errorCode = 0;
  const char* errorMessage = nullptr;
  std::cout << "\nError stack:\n";
  while (TSLErrorStack::next(&errorCode, &errorMessage))
  {
    std::cerr << "Error code: " << errorCode << ", message: " << (errorMessage ? errorMessage : "Unknown") << '\n';
  }
}

bool FindArg(const std::string& arg, int argc, char* argv[])
{
  for (int i = 1; i < argc; ++i)
  {
    if (arg == argv[i])
    {
      return true;
    }
  }
  return false;
}

int main(int argc, char* argv[])
{
  enum Args
  {
    InputFile = 1,
    FilterName,
    ProjectFile,
    LayerName,
    FeatureBookSectionName,
    OutputFile,

    MinArgCount
  };
	if (argc < MinArgCount) {
		std::cerr << "Usage: example <inputFile> <filter> <project.mlp> <layerName> <featureBookSectionName> <output.map> [-s] [-v]\n";
    std::cerr << "  -s: Save the project after adding data (default: false)\n";
    std::cerr << "  -v: Verbose output (default: false)\n";
		return 1;
	}

  std::string inputFile = argv[InputFile];
  std::string filterName = argv[FilterName];
  std::string projectFile = argv[ProjectFile];
  std::string layerName = argv[LayerName];
  std::string featureBookSectionName = argv[FeatureBookSectionName];
  std::string outputFile = argv[OutputFile];

  bool saveProject = FindArg("-s", argc, argv);
  bool verbose = FindArg("-v", argc, argv);

  if (verbose)
  {
    std::cout << "Input file:                " << inputFile << '\n';
    std::cout << "Filter name:               " << filterName << '\n';
    std::cout << "Project file:              " << projectFile << '\n';
    std::cout << "Layer name:                " << layerName << '\n';
    std::cout << "Feature book section name: " << featureBookSectionName << '\n';
    std::cout << "Output file:               " << outputFile << '\n';
    std::cout << "Save project:              " << (saveProject ? "true" : "false") << '\n';
    std::cout << "Verbose:                   " << (verbose ? "true" : "false") << '\n';
    std::cout << "----------------------------------------\n";
  }

  if (!std::filesystem::exists(inputFile)) {
    std::cerr << "Input file does not exist: " << inputFile << '\n';
    return 1;
  }
  if (!std::filesystem::exists(projectFile)) {
    std::cerr << "Project file does not exist: " << projectFile << '\n';
    return 1;
  }

	try {
    if (verbose) {
      std::cout << "Loading filter: " << filterName << ": ";
    }
    auto* filter = envitia::loadFilter(filterName); // Loads SHP.
    if (!filter) {
      printErrorStack();
      return 1;
    }
    if (verbose) {
      std::cout << ".\n";
    }

    if (verbose) {
      std::cout << "Creating MapLink project: ";
    }
		envitia::MapLinkProject project;
		if (!project.create()) {
      printErrorStack();
      return 1;
    }
    if (verbose) {
      std::cout << ".\n";
    }

    auto absoluteProjectPath = std::filesystem::absolute(projectFile);
    if (verbose) {
      std::cout << "Loading project from: " << absoluteProjectPath << ": ";
    }    
		if (!project.load(absoluteProjectPath))
		{
      printErrorStack();
			return 1;
		}
    if (verbose) {
      std::cout << ".\n";
    }

    if (verbose) {
      std::cout << "Finding layer in project: " << layerName << ": ";
    }
    auto* layer = project.findLayer(layerName);
    if (!layer) {
      std::cerr << "\nLayer not found in project: " << layerName << '\n';
      return 1;
    }
    if (verbose) {
      std::cout << ".\n";
    }
    
    if (verbose) {
      std::cout << "Finding feature book section in project: " << featureBookSectionName << ": ";
    }
    auto* section = project.findFeatureBookSection(featureBookSectionName);
    if (!section) {
      std::cerr << "\nFeature book section not found in project: " << featureBookSectionName << '\n';
      return 1;
    }
    if (verbose) {
      std::cout << ".\n";
    }

    const std::string datasetName = std::filesystem::path(inputFile).filename().stem().string();
    if (verbose) {
      std::cout << "Creating dataset with name: " << datasetName << ": ";
    }
		auto* dataset = project.createDataset(layer, filter, section, &datasetName);
    if (!dataset) {
      printErrorStack();
      return 1;
    }
    if (verbose) {
      std::cout << ".\n";
    }

    if (verbose) {
      std::cout << "Adding data from input file: " << inputFile << ": ";
    }
		if (!project.addData(dataset, std::filesystem::absolute(inputFile))) {
      printErrorStack();
      return 1;
    }
    if (verbose) {
      std::cout << ".\n";
    }

		if (saveProject)
    {
      if (verbose) {
        std::cout << "Saving project to: " << std::filesystem::absolute(projectFile) << ": ";
      }
      if (!project.save(std::filesystem::absolute(projectFile))) {
        printErrorStack();
        return 1;
      }
    }
    if (verbose) {
      std::cout << ".\n";
    }

    if (verbose) {
      std::cout << "Selecting all layers for map creation: ";
    }
		if (!project.SelectAllLayersForMap()) {
      printErrorStack();
      return 1;
    }
    if (verbose) {
      std::cout << ".\n";
    }

    if (verbose) {
      std::cout << "Creating map file: " << std::filesystem::absolute(outputFile) << ": ";
    }
		if (!project.CreateMap(std::filesystem::absolute(outputFile))) {
      printErrorStack();
      return 1;
    }
    if (verbose) {
      std::cout << ".\n";
    }
    
    std::cout << "Map creation completed successfully.\n";
	}
	catch (const std::exception& error) {
    std::cout << "Exception: " << error.what() << '\n';
    printErrorStack();
		return 1;
	}
	return 0;
}
