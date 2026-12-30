import type Data from '../../../../../data/this.js';
import JsonWriter from '../../../kind/json/writer.js';

/** plang's own writer: json where every Data says what it is. Its name is never written: whoever reads it names it. */
export default class Writer extends JsonWriter {
    /** A Data begins, its value written next. `layer`: it says its `@schema`. */
    beginRecord(data: Data, layer: boolean): void {
        this.beginObject();
        if (layer) { this.name('@schema'); this.string('data'); }
        if (!data.type.isNull) { this.name('type'); data.type.output(this); }
        this.name('value');
    }

    /** The Data's value is written: what was added to it follows. */
    async endRecord(data: Data): Promise<void> {
        if (data.hasProperty) { this.name('property'); await data.property.output(this); }
        this.endObject();
    }
}
