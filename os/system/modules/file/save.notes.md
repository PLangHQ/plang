Path — the file to write · say: `to file '<path>'` · builder: as the step writes it
Value — what to write · say: the content, inline · builder: `save %x% to file …` saves %x%
Encryption — only when the step asks for the file to be encrypted; a step that says nothing about encryption has none. It holds what the step says about how (`key`, `password`, `algorithm`, as `encrypt` takes them); asked for with nothing said about how, it is `%!crypto.setting.encryption%`.
Returns — the path that was written.
