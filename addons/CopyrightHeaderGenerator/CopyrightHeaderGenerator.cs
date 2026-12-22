#if TOOLS
using System;
using System.Collections.Generic;
using System.IO;
using Godot;
using FAccess = Godot.FileAccess;

[ Tool ]
public partial class CopyrightHeaderGenerator : EditorPlugin
{
	private const string CONST_FILENAME_PLACEHOLDER = "{FILENAME}";
	private const string CONST_PROJECT_NAME_PLACEHOLDER = "{PROJECT_NAME}";
	private const string CONST_AUTHOR_PLACEHOLDER = "{AUTHOR}";
	private const string CONST_COPYRIGHT_NOTICE_PLACEHOLDER = "{COPYRIGHT_NOTICE}";
	private const string CONST_PROJECT_NAME = "SOME_AWESOME_PROJECT";
	private const string CONST_AUTHOR = "SOME_NAME";
	private const string CONST_COPYRIGHT_NOTICE = "Copyright (c) < Year > < Anything Proper >";
	private const string CONST_COPYRIGHT_MARKER = "/*  Copyright:";
	private const string CONST_FILE_CSHARP_EXTENSION = ".cs";
	private const string CONST_FILE_GDSHADER_EXTENSION = ".gdshader";
	// private const string CONST_FILE_GDSCRIPT_EXTENSION = ".gd"; // Never used gdscript and idk how it works, more than welcome if anyone contributes

	private EditorFileSystem FileSystem;
	private static string CopyrightedText = string.Empty;

	public override void _EnterTree()
	{
		GD.Print( $"[ CopyrightHeaderGenerator ]: Plugin Initialising..." );

		FileSystem = EditorInterface.Singleton.GetResourceFilesystem();
		FileSystem.FilesystemChanged += StartOperationWithScriptFiles;

		GD.Print( $"[ CopyrightHeaderGenerator ]: Plugin Initialised..." );
	}

	public override void _ExitTree()
	{
		GD.Print( $"[ CopyrightHeaderGenerator ]: Plugin Deinitializing..." );

		FileSystem?.FilesystemChanged -= StartOperationWithScriptFiles;
		FileSystem = null;
		CopyrightedText = string.Empty;

		GD.Print( $"[ CopyrightHeaderGenerator ]: Plugin Deinitialized..." );
	}

	public override void _Ready()
	{
		CopyrightedText = LoadCopyrightedHeaderText();
		StartOperationWithScriptFiles();
	}

	private static void StartOperationWithScriptFiles()
	{
		if( string.IsNullOrEmpty( CopyrightedText ) )
		{
			return;
		}

		string[] filePaths = GetNecessaryScriptFilesPath();

		foreach( string filePath in filePaths )
		{
			if( !TryGetFileContents( filePath, out string fileContents ) )
			{
				continue;
			}

			int markerIndex = fileContents.IndexOf( CONST_COPYRIGHT_MARKER, StringComparison.Ordinal );
			if( markerIndex >= 0 && markerIndex < 1024 )
			{
				continue;
			}

			string fileTypeName = "script";
			string fileExtension = Path.GetExtension( filePath );

			if( string.Equals( fileExtension, CONST_FILE_CSHARP_EXTENSION, StringComparison.OrdinalIgnoreCase ) )
			{
				fileTypeName = "C#";
			}
			// else if( string.Equals( fileExtension, CONST_FILE_GDSCRIPT_EXTENSION, StringComparison.OrdinalIgnoreCase ) )
			// {
			// 	fileTypeName = "Godot Script";
			// }
			else if( string.Equals( fileExtension, CONST_FILE_GDSHADER_EXTENSION, StringComparison.OrdinalIgnoreCase ) )
			{
				fileTypeName = "Godot Shader";
			}

			if( WriteFileContents( filePath, fileContents ) )
			{
				GD.Print( $"[ CopyrightHeaderGenerator ]: Plugin updated { fileTypeName } file \"{ Path.GetFileName( filePath ) }\"" );
			}
			else
			{
				GD.Print( $"[ CopyrightHeaderGenerator ]: Plugin failed to update { fileTypeName } file \"{ Path.GetFileName( filePath ) }\"" );
			}
		}
	}

	private static string[] GetNecessaryScriptFilesPath( string DirectoryPath = "res://" )
	{
		List< string > scriptFiles = [];

		foreach( string fileName in ResourceLoader.ListDirectory( DirectoryPath ) )
		{
			string fullPath = DirectoryPath.PathJoin( fileName );

			if( fileName.EndsWith( '/' ) )
			{
				scriptFiles.AddRange( GetNecessaryScriptFilesPath( fullPath ) );
			}
			else if( fileName.EndsWith( CONST_FILE_CSHARP_EXTENSION, StringComparison.OrdinalIgnoreCase ) /*|| fileName.EndsWith( CONST_FILE_GDSCRIPT_EXTENSION, StringComparison.OrdinalIgnoreCase ) */|| fileName.EndsWith( CONST_FILE_GDSHADER_EXTENSION, StringComparison.OrdinalIgnoreCase ) )
			{
				scriptFiles.Add( fullPath );
			}
		}

		return [ ..scriptFiles ];
	}

	private static bool TryGetFileContents( string filePath, out string fileContents )
	{
		using FAccess readFile = FAccess.Open( filePath, FAccess.ModeFlags.Read );
		if( readFile == null )
		{
			GD.PrintErr( $"[ CopyrightHeaderGenerator ]: Plugin failed to open file \"{ filePath }\" for reading, Error: { FAccess.GetOpenError() }" );

			fileContents = string.Empty;
			return false;
		}

		fileContents = readFile.GetAsText();
		return true;
	}

	private static bool WriteFileContents( string filePath, string fileContents )
	{
		string header = GenerateCopyrightHeader( filePath );
		if( string.IsNullOrEmpty( header ) )
		{
			return false;
		}

		using FAccess writeFile = FAccess.Open( filePath, FAccess.ModeFlags.Write );
		if( writeFile == null )
		{
			GD.PrintErr( $"[ CopyrightHeaderGenerator ]: Plugin failed to open file \"{ filePath }\" for writing, Error: { FAccess.GetOpenError() }" );
			return false;
		}

		return writeFile.StoreString( string.Concat( header, fileContents ) );
	}

	private static string GenerateCopyrightHeader( string filePath )
	{
		int headerLineEnd = CopyrightedText.IndexOf( '\n' );
		if( headerLineEnd < 0 )
		{
			GD.PrintErr( "[ CopyrightHeaderGenerator ]: Invalid copyright template. Header border not found." );
			return string.Empty;
		}

		int headerWidth = headerLineEnd;
		if( CopyrightedText[ headerWidth - 1 ] == '\r' )
		{
			headerWidth--;
		}

		string header = CopyrightedText;
		header = ReplacePlaceholderLine( header, CONST_FILENAME_PLACEHOLDER, Path.GetFileName( filePath ), headerWidth );
		if( string.IsNullOrEmpty( header ) )
		{
			return string.Empty;
		}

		header = ReplacePlaceholderLine( header, CONST_PROJECT_NAME_PLACEHOLDER, CONST_PROJECT_NAME, headerWidth );
		if( string.IsNullOrEmpty( header ) )
		{
			return string.Empty;
		}

		header = ReplacePlaceholderLine( header, CONST_AUTHOR_PLACEHOLDER, CONST_AUTHOR, headerWidth );
		if( string.IsNullOrEmpty( header ) )
		{
			return string.Empty;
		}

		header = ReplacePlaceholderLine( header, CONST_COPYRIGHT_NOTICE_PLACEHOLDER, CONST_COPYRIGHT_NOTICE, headerWidth );
		return header;
	}

	private static string ReplacePlaceholderLine( string template, string placeholder, string value, int headerWidth )
	{
		int placeholderIndex = template.IndexOf( placeholder, StringComparison.Ordinal );
		if( placeholderIndex < 0 )
		{
			GD.PrintErr( $"[ CopyrightHeaderGenerator ]: Placeholder \"{ placeholder }\" not found in copyright template." );
			return string.Empty;
		}

		int lineStart = template.LastIndexOf( '\n', placeholderIndex ) + 1;
		int lineEnd = template.IndexOf( '\n', placeholderIndex );
		if( lineEnd < 0 )
		{
			lineEnd = template.Length;
		}

		int lineContentEnd = lineEnd;
		if( lineContentEnd > lineStart && template[ lineContentEnd - 1 ] == '\r' )
		{
			lineContentEnd--;
		}

		string linePrefix = template[ lineStart..placeholderIndex ];
		int suffixStart = placeholderIndex + placeholder.Length;
		string lineSuffix = template[ suffixStart..lineContentEnd ].Trim();

		if( !string.Equals( lineSuffix, "*/", StringComparison.Ordinal ) )
		{
			GD.PrintErr( $"[ CopyrightHeaderGenerator ]: Invalid template line for placeholder \"{ placeholder }\"." );
			return string.Empty;
		}

		int padding = headerWidth - linePrefix.Length - value.Length - lineSuffix.Length;
		if( padding < 0 )
		{
			GD.PrintErr( $"[ CopyrightHeaderGenerator ]: Value for placeholder \"{ placeholder }\" exceeds the copyright header width." );
			return string.Empty;
		}

		string replacementLine = string.Concat( linePrefix, value, new string( ' ', padding ), lineSuffix );
		return string.Concat( template[ ..lineStart ], replacementLine, template[ lineContentEnd..] );
	}

	private static string LoadCopyrightedHeaderText( string filePath = "res://addons/CopyrightHeaderGenerator/CopyrightText.txt" )
	{
		if( !FAccess.FileExists( filePath ) )
		{
			GD.PrintErr( $"[ CopyrightHeaderGenerator ]: CopyrightHeaderText file was not found at path \"{ filePath }\"" );
			return string.Empty;
		}

		using FAccess file = FAccess.Open( filePath, FAccess.ModeFlags.Read );
		if( file == null )
		{
			GD.PrintErr( $"[ CopyrightHeaderGenerator ]: Failed to open copyright header file \"{ filePath }\"" );
			return string.Empty;
		}

		return string.Concat( file.GetAsText(), "\n\n\n" );
	}
}
#endif