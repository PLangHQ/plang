# security v14: run 8 of stage 1 (298c996c8)

Against 1e0bf3532, the brief's four security points: what deletes a database without the question, who can delete another
user's, one user making others wait or filling memory, and whether a row id is taken for a secret. Semgrep first, then the
changed files read, then probes for what reading left open.
