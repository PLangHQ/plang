# List Module

Work with lists (arrays) and collections. Lists are ordered, zero-indexed, and can hold any type of value. An index is a whole number: one with a fraction (`%list[1.5]%`) is an error, never rounded or cut.

## Actions

### add

Add an item to a list. Creates the list if the variable was never set or is empty. An empty text is a text, so adding to it is refused.

A step that adds to a variable (`add %x% to %y%`) is this action, also when nothing shows what `%y%` holds. To add to a file, the step names the file: see [adding to a file](../../doc/files-and-permissions.md#adding-to-a-file).

An item added to a list of a [schema](../../Documentation/v0.2/schema.md#later-writes) is checked first: one that doesn't fit stops the step, and the list is as it was.

```plang
/ Build a list
- add 'apple' to %fruits%, write to %fruits%
- add 'banana' to %fruits%, write to %fruits%

/ Add at specific index
- add 'cherry' to %fruits% at index 0, write to %fruits%

/ Add objects
- add {name: "Product1", price: 111} to list, write to %products%
- add {name: "Product2", price: 222} to list, write to %products%
```

**Parameters:**

| Name | Type | Required | Default | Description |
|------|------|----------|---------|-------------|
| ListName | string | yes | — | Variable name of the list |
| Value | object | no | — | Item to add |
| AtIndex | int | no | -1 | Insert at this index (-1 = append) |

### remove

Remove an item from a list by value or index.

```plang
/ Remove by value
- remove 'banana' from %fruits%

/ Remove by index
- remove item at index 0 from %fruits%
```

**Parameters:**

| Name | Type | Required | Default | Description |
|------|------|----------|---------|-------------|
| ListName | string | yes | — | Variable name of the list |
| Value | object | no | — | Value to remove |
| AtIndex | int | no | -1 | Index to remove (-1 = use Value) |

### get

Get an item at a specific index.

```plang
- get item at index 2 from %fruits%, write to %third%
```

**Parameters:**

| Name | Type | Required | Description |
|------|------|----------|-------------|
| ListName | string | yes | Variable name of the list |
| Index | int | yes | Zero-based index |

### set

Replace an item at a specific index.

```plang
- set item at index 0 in %fruits% to 'mango'
```

**Parameters:**

| Name | Type | Required | Description |
|------|------|----------|-------------|
| ListName | string | yes | Variable name of the list |
| Index | int | yes | Zero-based index |
| Value | object | no | New value |

### count

Get the number of items in a list or dictionary.

```plang
- count items in %fruits%, write to %total%
```

**Parameters:**

| Name | Type | Required | Description |
|------|------|----------|-------------|
| ListName | string | yes | Variable name of the collection |

**Returns:** Integer count. Returns 0 if not a collection.

### first

Get the first item.

```plang
- get first item from %fruits%, write to %firstFruit%
```

### last

Get the last item.

```plang
- get last item from %fruits%, write to %lastFruit%
```

### contains

Check if a list or dictionary contains a value.

```plang
- check if %fruits% contains 'apple', write to %hasApple%
```

**Returns:** `true` or `false`.

### indexof

Find the index of a value.

```plang
- get index of 'banana' in %fruits%, write to %idx%
```

**Returns:** Zero-based index, or -1 if not found.

### sort, filter and group

`list.query` answers a **new** list and never changes the one it read.

```plang
- sort %numbers%
- sort %users% by age, highest first, write to %oldest%
- filter %users% where age > 20, write to %adults%
```

With no `write to`, the builder writes the answer back to the list it read, so `sort %numbers%` leaves `%numbers%` sorted. A list written in the step (`sort [3, 1, 2]`) has no variable to go back to, so its answer is in `%!data%`. A query that fails under `on error ignore` with no `write to` does not keep the old list in the variable.

### reverse

Reverse a list in place.

```plang
- reverse %items%
```

### join

Join list items into a string.

```plang
- join %fruits% with ', ', write to %fruitString%
/ "apple, banana, cherry"

- join %words% with ' ', write to %sentence%
```

**Parameters:**

| Name | Type | Required | Default | Description |
|------|------|----------|---------|-------------|
| ListName | string | yes | — | Variable name of the list |
| Separator | string | no | "," | Separator between items |

### split

Split a string into a list.

```plang
- split 'apple,banana,cherry' by ',', write to %fruits%
- split 'hello world' by ' ', write to %words%
```

**Parameters:**

| Name | Type | Required | Default | Description |
|------|------|----------|---------|-------------|
| Value | string | yes | — | String to split |
| Separator | string | no | "," | Delimiter |
| RemoveEmpty | bool | no | false | Remove empty entries |

### flatten

Flatten nested lists into a single list.

```plang
- set %nested% = [[1, 2], [3, [4, 5]]]
- flatten %nested%, write to %flat%
/ [1, 2, 3, 4, 5]
```

### unique

Remove duplicate items from a list.

```plang
- get unique items from %items%, write to %distinct%
```

### range

Generate a list of numbers.

```plang
/ 1 to 10
- create range from 1 to 10, write to %numbers%

/ Even numbers: 0, 2, 4, 6, 8, 10
- create range from 0 to 10 step 2, write to %evens%
```

**Parameters:**

| Name | Type | Required | Default | Description |
|------|------|----------|---------|-------------|
| Start | int | yes | — | Start value (inclusive) |
| End | int | yes | — | End value (inclusive) |
| Step | int | no | 1 | Increment between values |

## Examples

### Build and Process a List

```plang
Start
- add {name: "Product1", price: 111} to list, write to %products%
- add {name: "Product2", price: 222} to list, write to %products%
- count items in %products%, write to %total%
- write out 'Total products: %total%'
- foreach %products%, call ShowProduct item=%product%

ShowProduct
- write out '%product.name% - $%product.price%'
```

### Dictionary Operations

```plang
Start
- add 'key1', 'Hello', write to %dict%
- add 'key2', 'World', write to %dict%
- check if %dict% contains 'key1', write to %hasKey%
- count items in %dict%, write to %size%
```
