# CVSpp
 Tools for CVS++
 Tools to validate CVS++ files and to convert them to other formats.

## Table of Contents

- [About](#about)
- [Features](#features)
- [Requirements](#requirements)
- [Tests](#tests)
- [Authors](#authors)
- [Contact](#contact)
- [Technical details](#technical-details)
  - [CVS++ headers](#cvs-headers)
    - [CVS++ header grammar](#cvs-header-grammar)

## About

 This project will contain tools to validate CVS++ files and to convert them to other formats, like XMS and JSON.

 It will use TDD, so an important part of it will be files containing well-formed CVS++ data as well as incorrect data.
 
 CVS++ (draft) specification can be found in [CVS++ draft](https://datatracker.ietf.org/doc/draft-mscaldas-csvpp/)
 
 Another good reference is [CVS++ home](https://csvplusplus.com/)

## Features

- CVS++ data files - Files with valid and invalid CVS++ data, clearly named
- CVS++ error codes - A list of possible errors in CVS++ data, with an associated code
- CVS++ validation tool - Given a file name or content pasted into the tool, shows that the data is valid or the first few errors (as many as possible)
- CVS++ convertion tools - Convert a file from CVS++ to other formats, like XML and JSON.

## Requirements

- Visual Studio or Visual Studio Code. In the future, other C# compilers will be supported.

## Tests

 This project uses xUnit for unit tests.

## Authors

- Nelson Ferrari - [@nelsonhf](https://github.com/nelsonhf)

## Contact

Project link: https://github.com/nelsonhf/CVSpp

## Technical details

### CVS++ headers

A header is mandatory in CVS++ because, without it, almost all its advanced features are unavailable, turning the file into a simple CSV file. It is the first line of the file.

Even if not explicitly required, we will assume the following features:

- The header fields are on a single line; there are no line breaks.
  - Line breaks are CRLF ("\r\n"), LF ("\n"), or CR ("\r"). They depend on the operating system, and they are consistent throughout the file.
- The header does not contain empty fields or fields containing only whitespace, and all fields are unique.
  - The fields in the header are the column names, used to identify the data in the corresponding columns.
- The fields in the header are separated by commas, pipes, tabs, or semicolons. This character is called the separator.
  - The header determines the separator, which is the character that appears most often on that line and is not inside of a grouping or repetition definition.
	- For example, if the first line contains 3 commas, 2 pipes, and 1 tab, the separator will be a comma.
  - If there is a tie between two or more separators, the separator will be the first one that appears in the line.
	- For example, if the first line contains 3 commas, 3 pipes, and 1 tab, and the comma appears before the pipe, it will be the separator.
  - If the header doesn't have a separator, the file has a single column, and the header is the column name.
  - When the header defines repeated values or structured fields, the header field is easily identifiable by its definition, and the separator is the first character after the field definition.
	- For example, if the header contains "id,notes[|],tags[;]", the separator is a comma, and the fields are "id", "notes", and "tags". The "notes" field contains values separated by a pipe, and the "tags" field contains values separated by a semicolon.
  - The separator is consistent throughout the file and matches the one used in the rest of the file.
  - Header fields must not contain the separator character, as it would create parsing ambiguity in the file.
- The header fields are not quoted, even if they contain special characters.
  - If a header field contains a comma, pipe, tab, or semicolon, it is considered part of the field name, and not as a separator.
- For compatibility with other data formats, header fields should not contain whitespace and non-printable characters. If they do, they will be considered part of the field name, not an error.
- For readability, header fields should not contain leading or trailing whitespace. If they do, the whitespace will be considered part of the field name, not an error.
  - Leading or trailing whitespace in header fields can be confusing, as names that appear the same will actually differ because of it.
	- For example, "name" and " name " would be considered two different fields, which can lead to errors in data processing.
- The header identifies the columns in the file and is not considered part of the data. Therefore, it is not included in the row count or in the data validation process.
- Any error in the header will be treated as a file error and prevent validation of the rest of the file.
  - For example, if the header contains duplicate fields, the entire file will be considered invalid, and no further validation will be performed.

#### CVS++ header grammar
```
header              ::= field (separator field)* end_of_line
field               ::= field_name (repetition_mark)* (component_list)*
field_name          ::= non_empty_string
repetition_mark     ::= "[]" | "[" item_separator "]"
component_list      ::= component_separator "(" field (component_separator field)* ")"
separator           ::= "," | "|" | "\t" | ";"
item_separator      ::= "~" | separator_character
component_separator ::= "^" | separator_character
separator_character ::= "," | "|" | "\t" | ";" | "~" | "^" | "!" | "@" | "#" | "$" | "%" | "&" | "*" | "-" | "_" | "+" | "=" | "/" 
                      | "?" | "<" | ">" | ":" | "'" | "`"
end_of_line         ::= "\n" | "\r" | "\r\n"
```
